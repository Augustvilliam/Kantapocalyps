using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kantarellworld
{
    public enum GrowthTool { Mycelium, Mushroom, Spore }

    public sealed class MyceliumGrowthController : MonoBehaviour
    {
        [SerializeField] private ForestTerrain terrain;
        [SerializeField] private Transform originalMushroom;
        [SerializeField] private UnityEngine.Camera worldCamera;
        [SerializeField, Min(0.5f)] private float maximumGrowthDistance = 4.5f;
        [SerializeField, Min(0.1f)] private float growthSpeed = 1.8f;
        [SerializeField, Min(0.01f)] private float lineWidth = 0.055f;
        [SerializeField, Min(0)] private float pathVariation = 0.22f;
        [SerializeField] private Color myceliumColor = new Color(1,0.83f,0.22f);
        [SerializeField, Min(0.1f)] private float rootDepth = 0.45f;
        [SerializeField, Min(0.1f)] private float minimumNodeSpacing = 0.45f;
        [SerializeField, Min(0.1f)] private float mushroomSpacing = 1.6f;
        [SerializeField, Range(0.1f,0.9f)] private float offspringScale = 0.6f;
        [SerializeField, Min(0.1f)] private float mushroomGrowthDuration = 2;
        [SerializeField, Min(1)] private float nodePickPixels = 14;
        [SerializeField, Min(1)] private float maximumHealth = 100;
        [SerializeField, Min(0)] private float disconnectedHealthDecay = 2;
        [SerializeField, Range(0.1f,0.9f)] private float disconnectedScale = 0.55f;
        [SerializeField] private Sprite[] alternateSprites = new Sprite[0];
        [Header("Passive fruiting — 0.1.1")]
        [SerializeField] private bool passiveFruitingEnabled = true;
        [Tooltip("Final size relative to a manually planted offspring, not to the original.")]
        [SerializeField] private Vector2 passiveSizeRange = new Vector2(0.4f,0.6f);
        [Tooltip("Seconds from first bud to mature passive mushroom.")]
        [SerializeField] private Vector2 passiveGrowthDurationRange = new Vector2(90,180);
        [Tooltip("Independent initial delay and retry interval for every empty connected node.")]
        [SerializeField] private Vector2 passiveRecheckIntervalRange = new Vector2(5,12);
        [Tooltip("Allowed overlap as a fraction of the smaller mushroom's mature width. Hard-capped at 25%.")]
        [SerializeField, Range(0,0.25f)] private float passivePlacementTolerance = 0.15f;
        [Header("Local root seeking — 0.1.2")]
        [SerializeField] private bool automaticRootSeekingEnabled = true;
        [Tooltip("Maximum world-space distance between an isolated mushroom's node and an already connected node.")]
        [SerializeField, Min(0.1f)] private float rootSeekingRange = 2;
        [SerializeField, Min(0.1f)] private float rootSeekingSpeed = 0.7f;
        [SerializeField, Min(0.1f)] private float rootSeekingInterval = 1;
        private float rootSearchRemaining;
        private readonly Dictionary<int,ColonyGraph.Edge> seekingRoots = new Dictionary<int,ColonyGraph.Edge>();
        private readonly List<int> finishedSeekingRoots = new List<int>();
        private sealed class PassiveCandidate
        {
            public float Remaining;
            public float SizeMultiplier;
            public float Duration;
        }
        private readonly Dictionary<int,PassiveCandidate> passiveCandidates = new Dictionary<int,PassiveCandidate>();
        private System.Random passiveRandom;
        private readonly List<MushroomEntity> mushrooms = new List<MushroomEntity>();
        private MyceliumGrowthRenderer growthRenderer;
        private Transform runtimeRoot;
        private ColonyGraph.Edge activeEdge;
        private bool emerging;
        private int sourceWhenStarted;
        public ColonyGraph Graph { get; private set; }
        public int SelectedNodeId { get; private set; }
        public GrowthTool Tool { get; private set; }
        public string Status { get; private set; } = "Välj en nod och klicka i jorden för att växa.";
        public string TargetHint { get; private set; }
        public bool IsGrowing => activeEdge != null;
        public int MushroomCount { get { int count = 0; foreach (var entity in mushrooms) if (entity.IsAlive) count++; return count; } }
        public int DisconnectedCount { get { int count = 0; foreach (var entity in mushrooms) if (entity.IsAlive && !entity.IsConnected) count++; return count; } }
        public int DeadCount { get { int count = 0; foreach (var entity in mushrooms) if (!entity.IsAlive) count++; return count; } }
        public IReadOnlyList<MushroomEntity> Mushrooms => mushrooms;
        public SporePropagationController Spores { get; private set; }
        public MushroomEntity InspectedMushroom { get; private set; }
        public MushroomEntity PropagationSource
        {
            get
            {
                var selected = mushrooms.Find(entity => entity.NodeId == SelectedNodeId && entity.CanPropagate);
                return selected ? selected : mushrooms.Find(entity => entity.IsOriginal);
            }
        }
        public float GrowthProgress => activeEdge == null ? 0 : activeEdge.Progress;
        public float MaximumGrowthDistance => maximumGrowthDistance;
        public bool PassiveFruitingEnabled
        {
            get => passiveFruitingEnabled;
            set { passiveFruitingEnabled = value; if (!value) passiveCandidates.Clear(); }
        }
        public int SeekingRootCount => seekingRoots.Count;
        public bool AutomaticRootSeekingEnabled
        {
            get => automaticRootSeekingEnabled;
            set { automaticRootSeekingEnabled = value; if (!value && Graph != null) CleanUpSeekingRoots(); }
        }

        public void Configure(ForestTerrain forest, Transform original, UnityEngine.Camera camera)
        {
            terrain = forest; originalMushroom = original; worldCamera = camera;
        }

        private void Start() => Initialize();

        public void Initialize()
        {
            if (Graph != null) return;
            if (!terrain || !originalMushroom || !worldCamera)
            {
                Debug.LogError("Mycelium requires terrain, original mushroom and camera.",this);
                enabled = false; return;
            }
            runtimeRoot = new GameObject("Runtime colony").transform;
            runtimeRoot.SetParent(transform, false);
            growthRenderer = runtimeRoot.gameObject.AddComponent<MyceliumGrowthRenderer>();
            growthRenderer.Initialize(myceliumColor, lineWidth);
            passiveCandidates.Clear();
            seekingRoots.Clear(); finishedSeekingRoots.Clear(); rootSearchRemaining = 0;
            passiveRandom = new System.Random();
            Graph = new ColonyGraph(new Vector2(originalMushroom.position.x, terrain.SurfaceHeight - rootDepth));
            SelectedNodeId = Graph.RootId;
            growthRenderer.AddNode(Graph.GetNode(Graph.RootId));
            var original = originalMushroom.GetComponent<MushroomEntity>();
            if (!original) original = originalMushroom.gameObject.AddComponent<MushroomEntity>();
            original.Initialize(Graph,Graph.RootId,true,originalMushroom.localScale,mushroomGrowthDuration);
            original.ConfigureIsolation(maximumHealth,disconnectedHealthDecay,disconnectedScale,0);
            mushrooms.Add(original);
            InspectedMushroom = original;
            Spores = GetComponent<SporePropagationController>();
            if (!Spores) Spores = gameObject.AddComponent<SporePropagationController>();
            Spores.Initialize(this,terrain,runtimeRoot);
            growthRenderer.AddMushroomAnchor(Graph.GetNode(Graph.RootId),originalMushroom.position.y);
            growthRenderer.Refresh(Graph,SelectedNodeId);
        }

        public void SelectTool(GrowthTool tool)
        {
            Tool = tool;
            Status = tool == GrowthTool.Mycelium ? "Klicka i jorden. Klicka på en frånkopplad nod för att ansluta den."
                : tool == GrowthTool.Mushroom ? "Klicka vid markytan för att låta en ny svamp växa fram."
                : "Klicka vid markytan för att skicka en spor från vald ansluten svamp, annars originalet.";
        }

        public bool SelectNode(int id)
        {
            if (Graph == null || !Graph.IsConnected(id)) return false;
            SelectedNodeId = id;
            var entity = mushrooms.Find(candidate => candidate.NodeId == id);
            if (entity) InspectedMushroom = entity;
            growthRenderer.Refresh(Graph,SelectedNodeId);
            Status = "Nod " + id + " vald som källa.";
            return true;
        }

        public void ResetColony()
        {
            if (Spores) Spores.Cancel();
            if (runtimeRoot)
            {
                runtimeRoot.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(runtimeRoot.gameObject); else DestroyImmediate(runtimeRoot.gameObject);
            }
            mushrooms.Clear(); Graph = null; activeEdge = null; emerging = false;
            Tool = GrowthTool.Mycelium; TargetHint = null;
            Initialize();
            Status = "Kolonin är återställd. Originalkantarellen är kvar.";
        }

        private void Update()
        {
            if (Graph == null) return;
            AdvanceSimulation(Time.deltaTime);
            Vector2 pointer = Vector2.zero;
            bool clicked = false, cancel = false, hasPointer = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) SelectTool(GrowthTool.Mycelium);
                if (keyboard.digit2Key.wasPressedThisFrame) SelectTool(GrowthTool.Mushroom);
                if (keyboard.digit3Key.wasPressedThisFrame) SelectTool(GrowthTool.Spore);
            }
            if (Mouse.current != null)
            {
                pointer = Mouse.current.position.ReadValue();
                clicked = Mouse.current.leftButton.wasPressedThisFrame;
                cancel = Mouse.current.rightButton.wasPressedThisFrame;
                hasPointer = true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectTool(GrowthTool.Mycelium);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectTool(GrowthTool.Mushroom);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectTool(GrowthTool.Spore);
            pointer = Input.mousePosition;
            clicked = Input.GetMouseButtonDown(0); cancel = Input.GetMouseButtonDown(1); hasPointer = true;
#endif
            if (!hasPointer || pointer.x < 0 || pointer.x >= Screen.width || pointer.y < 0 || pointer.y >= Screen.height
                || PrototypeUI.ContainsScreenPoint(pointer))
            {
                TargetHint = null; growthRenderer.ShowPreview(null,false); return;
            }
            if (cancel) { SelectNode(Graph.RootId); SelectTool(GrowthTool.Mycelium); }
            Vector3 world = worldCamera.ScreenToWorldPoint(new Vector3(pointer.x,pointer.y,-worldCamera.transform.position.z));
            Vector2 target = world;
            float pickRadius = Mathf.Max(minimumNodeSpacing,worldCamera.orthographicSize * 2 / Mathf.Max(1,Screen.height) * nodePickPixels);
            HandleWorldPointer(target,pickRadius,clicked);
        }

        public void HandleWorldPointer(Vector2 target, float pickRadius, bool clicked)
        {
            if (Graph == null) return;
            int hovered = FindNode(target,pickRadius);
            var hoveredMushroom = mushrooms.Find(entity => Mathf.Abs(target.x-entity.transform.position.x) < 0.6f
                && target.y >= terrain.SurfaceHeight && target.y <= entity.transform.position.y + 1.8f * entity.transform.localScale.y);
            if (Tool == GrowthTool.Mycelium && hoveredMushroom)
            {
                hovered = hoveredMushroom.NodeId;
                target = Graph.GetNode(hovered).Position;
                if (clicked) InspectedMushroom = hoveredMushroom;
            }
            if (hovered >= 0 && Graph.IsConnected(hovered) && Tool == GrowthTool.Mycelium)
            {
                TargetHint = "Klicka för att välja nod " + hovered + ".";
                growthRenderer.ShowPreview(null,true);
                if (clicked) SelectNode(hovered);
                return;
            }
            // Use the same hit target for preview and execution, including when zoomed out.
            if (hovered >= 0 && Tool == GrowthTool.Mycelium) target = Graph.GetNode(hovered).Position;
            if (Tool == GrowthTool.Spore)
            {
                bool sporeValid = Spores.ValidateTarget(target,out var sporePath,out string sporeHint);
                TargetHint = sporeHint;
                growthRenderer.ShowPreview(sporePath,sporeValid);
                if (clicked) TrySpore(target);
                return;
            }
            bool valid = ValidateRequest(target,Tool == GrowthTool.Mushroom,out var path,out _,out _,out string hint);
            TargetHint = hint;
            if (valid && hovered >= 0 && Tool == GrowthTool.Mycelium)
                TargetHint = "Klicka för att ansluta nod " + hovered + " till nätverket.";
            growthRenderer.ShowPreview(IsGrowing ? null : path,valid);
            if (clicked) TryGrow(target,Tool == GrowthTool.Mushroom);
        }

        public bool TryGrow(Vector2 target, bool mushroom)
        {
            if (!ValidateRequest(target,mushroom,out var path,out int existing,out Vector2 endpoint,out string reason))
            { Status = reason; return false; }
            if (existing == SelectedNodeId)
            {
                SpawnMushroom(existing);
                Status = "En ny kantarell växer fram.";
                return true;
            }
            var node = existing >= 0 ? Graph.GetNode(existing) : Graph.AddNode(endpoint);
            if (existing < 0) growthRenderer.AddNode(node);
            float length = 0;
            for (int i = 1; i < path.Length; i++) length += Vector2.Distance(path[i-1],path[i]);
            activeEdge = Graph.BeginEdge(SelectedNodeId,node.Id,path,Mathf.Max(0.2f,length / growthSpeed));
            emerging = mushroom; sourceWhenStarted = SelectedNodeId;
            growthRenderer.AddEdge(activeEdge);
            growthRenderer.ShowPreview(null,false);
            Status = mushroom ? "Mycelet växer mot en ny svamp…" : "Mycelet växer…";
            return true;
        }

        private bool ValidateRequest(Vector2 target, bool mushroom, out Vector2[] path, out int existing,
            out Vector2 endpoint, out string reason)
        {
            path = null; existing = -1; endpoint = target;
            reason = "Välj en ansluten nod.";
            if (Graph == null || !Graph.IsConnected(SelectedNodeId)) return false;
            if (IsGrowing) { reason = "Vänta tills tråden vuxit klart. Du kan välja nästa källa under tiden."; return false; }
            var source = Graph.GetNode(SelectedNodeId);
            if (mushroom) endpoint = new Vector2(target.x,terrain.SurfaceHeight - rootDepth);
            path = MyceliumPath.Create(source.Position,endpoint,pathVariation);
            if (mushroom)
            {
                if (Mathf.Abs(target.y - terrain.SurfaceHeight) > 1.5f)
                { reason = "Välj ett mål vid markytan."; return false; }
                if (!terrain.IsSurfaceAvailable(endpoint.x,offspringScale))
                { reason = "Svampen får inte plats här — sten eller skogens kant."; return false; }
                foreach (var entity in mushrooms)
                    if (Mathf.Abs(entity.transform.position.x - endpoint.x) < mushroomSpacing)
                    { reason = "För nära en befintlig svamp."; return false; }
            }
            if (!terrain.IsSoil(endpoint,lineWidth)) { reason = "Mycel måste växa under mossan och inom jorden."; return false; }
            if (Vector2.Distance(source.Position,endpoint) > maximumGrowthDistance)
            { reason = "För långt bort. Väx via en mellanliggande nod."; return false; }
            existing = FindNode(endpoint,minimumNodeSpacing);
            if (existing >= 0)
            {
                endpoint = Graph.GetNode(existing).Position;
                if ((!mushroom && (existing == SelectedNodeId || Graph.IsConnected(existing))) ||
                    (mushroom && Mathf.Abs(endpoint.y - (terrain.SurfaceHeight-rootDepth)) > 0.01f))
                { reason = "För nära en befintlig nod. Välj den för att fortsätta därifrån."; return false; }
                if (existing != SelectedNodeId && Graph.IsConnected(existing))
                { reason = "Välj denna nod som källa innan du låter en svamp växa fram."; return false; }
                if (existing != SelectedNodeId && Graph.HasValidConnection(SelectedNodeId,existing))
                { reason = "En rot mellan dessa noder växer redan."; return false; }
                path = MyceliumPath.Create(source.Position,endpoint,pathVariation);
            }
            if (Vector2.Distance(source.Position,endpoint) > maximumGrowthDistance)
            { reason = "Noden ligger utanför tillväxtens räckvidd."; return false; }
            if (Spores && Spores.IsFlying && Vector2.Distance(endpoint,new Vector2(Spores.TargetX,terrain.SurfaceHeight-rootDepth)) < minimumNodeSpacing)
            { reason = "Platsen är reserverad för sporen som är på väg."; return false; }
            if (mushroom)
            {
                if (!CanPlaceMushroom(endpoint.x))
                { reason = "Ytan är blockerad eller reserverad för en svamp."; return false; }
                if (!terrain.IsSurfaceAvailable(endpoint.x,offspringScale))
                { reason = "Den valda nodens yta är blockerad."; return false; }
                foreach (var entity in mushrooms)
                    if (Mathf.Abs(entity.transform.position.x-endpoint.x) < mushroomSpacing)
                    { reason = "För nära en befintlig svamp."; return false; }
            }
            if (TryCreateSoilPath(source.Position,endpoint,out path))
            {
                reason = mushroom ? "Klicka för att växa fram en ansluten svamp." : "Klicka för att växa en ny myceltråd.";
                return true;
            }
            reason = "Hela tråden måste få plats i jorden.";
            return false;
        }

        public void AdvanceSimulation(float seconds)
        {
            if (Graph == null) return;
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0)
                throw new System.ArgumentOutOfRangeException(nameof(seconds));
            float remaining = seconds;
            while (remaining > 0)
            {
                if (activeEdge != null && !activeEdge.IsValid)
                {
                    activeEdge = null; emerging = false; Status = "Den ogiltiga tråden avbröts.";
                }
                CleanUpSeekingRoots();
                SearchForNearbyNodes();
                PreparePassiveCandidates();
                float untilEdge = activeEdge == null ? float.PositiveInfinity : (1-activeEdge.Progress) * activeEdge.Duration;
                float untilSpore = Spores ? Spores.TimeUntilArrival : float.PositiveInfinity;
                float step = Mathf.Min(remaining,Mathf.Min(TimeUntilPassiveCheck(),Mathf.Min(untilEdge,untilSpore)));
                step = Mathf.Min(step,TimeUntilSeekingEvent());
                step = Mathf.Min(remaining,Mathf.Max(0.00001f,step));
                // Apply isolation damage before the edge completes, then process arrivals.
                // Splitting at events makes large and small time steps agree.
                foreach (var entity in mushrooms) entity.AdvanceGrowth(step);
                rootSearchRemaining = Mathf.Max(0,rootSearchRemaining-step);
                CleanUpSeekingRoots(); // Death cancels a root before its edge could complete this step.
                AdvancePassiveClocks(step);
                Graph.Advance(step);
                if (activeEdge != null && activeEdge.IsComplete)
                {
                    int destination = activeEdge.TargetId;
                    if (emerging) SpawnMushroom(destination);
                    if (SelectedNodeId == sourceWhenStarted) SelectedNodeId = destination;
                    activeEdge = null; emerging = false;
                    Status = "Ansluten! Fortsätt härifrån eller välj en äldre nod för att förgrena.";
                }
                if (Spores) Spores.AdvanceFlight(step);
                CleanUpSeekingRoots();
                EvaluatePassiveCandidates();
                remaining = Mathf.Max(0,remaining-step);
            }
            foreach (var entity in mushrooms) entity.RefreshAppearance();
            growthRenderer.Refresh(Graph,SelectedNodeId);
        }

        public bool TrySpore(Vector2 target)
        {
            bool success = Spores.TryLaunch(target,out string reason);
            Status = reason;
            growthRenderer.ShowPreview(null,false);
            return success;
        }

        public bool CanPlaceMushroom(float x)
        {
            if (!terrain.IsSurfaceAvailable(x,offspringScale)) return false;
            foreach (var entity in mushrooms)
                if (Mathf.Abs(entity.transform.position.x-x) < mushroomSpacing) return false;
            if (activeEdge != null && emerging && Mathf.Abs(Graph.GetNode(activeEdge.TargetId).Position.x-x) < mushroomSpacing) return false;
            if (Spores && Spores.IsFlying && Mathf.Abs(Spores.TargetX-x) < mushroomSpacing) return false;
            return true;
        }

        public bool HasSurfaceNode(float x) => FindNode(new Vector2(x,terrain.SurfaceHeight-rootDepth),minimumNodeSpacing) >= 0;

        public void EstablishSporeMushroom(float x)
        {
            if (!CanPlaceMushroom(x) || HasSurfaceNode(x)) { Status = "Sporens landningsplats är inte längre ledig."; return; }
            var node = Graph.AddNode(new Vector2(x,terrain.SurfaceHeight-rootDepth));
            growthRenderer.AddNode(node);
            SpawnMushroom(node.Id);
            Status = "En frånkopplad svamp har landat. Anslut dess nod med Mycel för att stoppa hälsotappet.";
        }

        private int FindNode(Vector2 position, float radius)
        {
            int result = -1;
            float closest = radius * radius;
            foreach (var node in Graph.Nodes)
            {
                float distance = (node.Position - position).sqrMagnitude;
                if (distance > closest) continue;
                closest = distance; result = node.Id;
            }
            return result;
        }

        private MushroomEntity SpawnMushroom(int nodeId, float sizeMultiplier = 1, float duration = -1, bool passive = false)
        {
            if (HasAssociatedMushroom(nodeId)) return null;
            var node = Graph.GetNode(nodeId);
            var clone = Instantiate(originalMushroom.gameObject,runtimeRoot);
            clone.name = (passive ? "Passive offspring — node " : "Offspring — node ") + nodeId;
            clone.transform.position = new Vector3(node.Position.x,originalMushroom.position.y,0);
            int variant = mushrooms.Count % (alternateSprites.Length+1);
            if (variant > 0 && alternateSprites[variant-1])
            {
                foreach (var renderer in clone.GetComponentsInChildren<MeshRenderer>()) renderer.enabled = false;
                var sprite = new GameObject("Chanterelle variant " + variant).AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(clone.transform,false);
                sprite.transform.localPosition = new Vector3(0,0,-2);
                sprite.sprite = alternateSprites[variant-1];
            }
            var entity = clone.GetComponent<MushroomEntity>();
            entity.Initialize(Graph,nodeId,false,originalMushroom.localScale * (offspringScale * sizeMultiplier),
                duration > 0 ? duration : mushroomGrowthDuration,passive);
            entity.ConfigureIsolation(maximumHealth,disconnectedHealthDecay,disconnectedScale,variant);
            mushrooms.Add(entity);
            if (!passive) InspectedMushroom = entity;
            growthRenderer.AddMushroomAnchor(node,originalMushroom.position.y,passive);
            return entity;
        }

        private bool HasAssociatedMushroom(int nodeId) => mushrooms.Exists(entity => entity.NodeId == nodeId);

        private void PreparePassiveCandidates()
        {
            if (!passiveFruitingEnabled) { passiveCandidates.Clear(); return; }
            foreach (var node in Graph.Nodes)
            {
                if (!Graph.IsConnected(node.Id) || HasAssociatedMushroom(node.Id) || passiveCandidates.ContainsKey(node.Id)) continue;
                var candidate = new PassiveCandidate();
                ResamplePassiveCandidate(candidate);
                passiveCandidates.Add(node.Id,candidate);
            }
        }

        private float TimeUntilPassiveCheck()
        {
            float next = float.PositiveInfinity;
            foreach (var pair in passiveCandidates)
                if (Graph.IsConnected(pair.Key) && !HasAssociatedMushroom(pair.Key)) next = Mathf.Min(next,pair.Value.Remaining);
            return next;
        }

        private void AdvancePassiveClocks(float seconds)
        {
            foreach (var pair in passiveCandidates)
                if (Graph.IsConnected(pair.Key) && !HasAssociatedMushroom(pair.Key)) pair.Value.Remaining -= seconds;
        }

        private void EvaluatePassiveCandidates()
        {
            foreach (var pair in passiveCandidates)
            {
                if (pair.Value.Remaining > 0.00001f || !Graph.IsConnected(pair.Key) || HasAssociatedMushroom(pair.Key)) continue;
                var node = Graph.GetNode(pair.Key);
                float radius = Mathf.Abs(originalMushroom.localScale.x * offspringScale * pair.Value.SizeMultiplier);
                if (CanPlacePassiveMushroom(node.Position.x,radius))
                    SpawnMushroom(node.Id,pair.Value.SizeMultiplier,pair.Value.Duration,true);
                else ResamplePassiveCandidate(pair.Value);
            }
        }

        private bool CanPlacePassiveMushroom(float x, float radius)
        {
            if (!terrain.IsSurfaceAvailable(x,radius)) return false;
            foreach (var entity in mushrooms)
            {
                float smallerWidth = 2 * Mathf.Min(radius,entity.MatureSurfaceRadius);
                float permittedOverlap = smallerWidth * Mathf.Clamp(passivePlacementTolerance,0,0.25f);
                if (Mathf.Abs(entity.transform.position.x-x) < radius + entity.MatureSurfaceRadius - permittedOverlap) return false;
            }
            // Respect the original, stricter placement rules for already accepted
            // manual/spore requests, so passive buds can never steal their landing.
            if (activeEdge != null && emerging && Mathf.Abs(Graph.GetNode(activeEdge.TargetId).Position.x-x) < mushroomSpacing) return false;
            if (Spores && Spores.IsFlying && Mathf.Abs(Spores.TargetX-x) < mushroomSpacing) return false;
            return true;
        }

        private float SamplePassiveRange(Vector2 range, float minimum, float maximum)
        {
            float a = Mathf.Clamp(range.x,minimum,maximum), b = Mathf.Clamp(range.y,minimum,maximum);
            return Mathf.Lerp(Mathf.Min(a,b),Mathf.Max(a,b),(float)passiveRandom.NextDouble());
        }

        private void ResamplePassiveCandidate(PassiveCandidate candidate)
        {
            candidate.Remaining = SamplePassiveRange(passiveRecheckIntervalRange,0.1f,float.MaxValue);
            candidate.SizeMultiplier = SamplePassiveRange(passiveSizeRange,0.01f,0.99f);
            candidate.Duration = SamplePassiveRange(passiveGrowthDurationRange,0.1f,float.MaxValue);
        }

        private bool TryCreateSoilPath(Vector2 source, Vector2 target, out Vector2[] path)
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                float variation = attempt == 4 ? 0 : pathVariation / Mathf.Pow(2,attempt);
                path = MyceliumPath.Create(source,target,variation);
                if (terrain.IsPathValid(path,lineWidth)) return true;
            }
            path = null;
            return false;
        }

        private void SearchForNearbyNodes()
        {
            if (!automaticRootSeekingEnabled || rootSearchRemaining > 0.00001f) return;
            rootSearchRemaining = Mathf.Max(0.1f,rootSeekingInterval);
            foreach (var entity in mushrooms)
            {
                if (entity.IsOriginal || !entity.IsAlive || entity.IsConnected || HasPendingConnection(entity.NodeId)) continue;
                var origin = Graph.GetNode(entity.NodeId);
                ColonyGraph.Node nearest = null;
                Vector2[] chosenPath = null;
                float closest = Mathf.Max(0.1f,rootSeekingRange);
                foreach (var target in Graph.Nodes)
                {
                    if (!Graph.IsConnected(target.Id) || target.Id == origin.Id || Graph.HasValidConnection(origin.Id,target.Id)) continue;
                    float distance = Vector2.Distance(origin.Position,target.Position);
                    if (distance > closest || !TryCreateSoilPath(origin.Position,target.Position,out var path)) continue;
                    closest = distance; nearest = target; chosenPath = path;
                }
                if (nearest == null) continue;
                float length = 0;
                for (int i = 1; i < chosenPath.Length; i++) length += Vector2.Distance(chosenPath[i-1],chosenPath[i]);
                var edge = Graph.BeginEdge(origin.Id,nearest.Id,chosenPath,Mathf.Max(0.25f,length / Mathf.Max(0.1f,rootSeekingSpeed)));
                seekingRoots.Add(origin.Id,edge);
                growthRenderer.AddEdge(edge);
            }
        }

        private bool HasPendingConnection(int nodeId)
        {
            foreach (var edge in Graph.Edges)
                if (edge.IsValid && !edge.IsComplete && (edge.SourceId == nodeId || edge.TargetId == nodeId)) return true;
            return false;
        }

        private float TimeUntilSeekingEvent()
        {
            if (!automaticRootSeekingEnabled) return float.PositiveInfinity;
            float next = float.PositiveInfinity;
            foreach (var entity in mushrooms)
            {
                if (!entity.IsAlive || entity.IsOriginal || entity.IsConnected) continue;
                next = Mathf.Min(next,rootSearchRemaining);
                if (!seekingRoots.TryGetValue(entity.NodeId,out var edge)) continue;
                next = Mathf.Min(next,(1-edge.Progress) * edge.Duration);
                if (entity.Health.DisconnectedDecay > 0) next = Mathf.Min(next,entity.Health.Current / entity.Health.DisconnectedDecay);
            }
            return next;
        }

        private void CleanUpSeekingRoots()
        {
            finishedSeekingRoots.Clear();
            foreach (var pair in seekingRoots)
            {
                var edge = pair.Value;
                if (edge.IsComplete) { finishedSeekingRoots.Add(pair.Key); continue; }
                var entity = mushrooms.Find(candidate => candidate.NodeId == pair.Key);
                if (automaticRootSeekingEnabled && entity && entity.IsAlive && !entity.IsConnected
                    && edge.IsValid && Graph.IsConnected(edge.TargetId) && terrain.IsPathValid(edge.Path,lineWidth)) continue;
                if (edge.IsValid) Graph.InvalidateEdge(edge.Id);
                finishedSeekingRoots.Add(pair.Key);
            }
            foreach (int nodeId in finishedSeekingRoots) seekingRoots.Remove(nodeId);
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEngine;

namespace Kantarellworld.Editor
{
    public static class MushroomSpriteAssets
    {
        private const string Folder = "Assets/_Project/Art/Mushrooms";

        public static Sprite[] EnsureSprites()
        {
            Directory.CreateDirectory(Folder);
            string[] names = { "Chanterelle_Wavy", "Chanterelle_Slender" };
            var result = new Sprite[2];
            for (int variant = 0; variant < 2; variant++)
            {
                string path = Folder + "/" + names[variant] + ".png";
                if (!File.Exists(path))
                {
                    var image = Draw(variant);
                    File.WriteAllBytes(path,image.EncodeToPNG());
                    Object.DestroyImmediate(image);
                    AssetDatabase.ImportAsset(path);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 128;
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.5f,0);
                    importer.SetTextureSettings(settings);
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                result[variant] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return result;
        }

        private static Texture2D Draw(int variant)
        {
            // Native placeholder art: two transparent sprites with the forest's flat golden palette.
            var texture = new Texture2D(256,256,TextureFormat.RGBA32,false);
            var pixels = new Color[256*256];
            Color gold = new Color(1,0.69f,0.055f);
            Color cap = new Color(1,0.79f,0.10f);
            Color rim = new Color(1,0.9f,0.34f);
            Color gills = new Color(0.86f,0.49f,0.045f);
            Vector2[] stem = variant == 0 ? Points(112,1, 142,1, 132,55, 139,117, 166,159, 105,160, 117,101, 119,49)
                : Points(114,1, 140,1, 133,66, 142,120, 158,162, 113,163, 122,106, 119,53);
            Vector2[] hat = variant == 0 ? Points(15,188, 21,213, 43,218, 61,205, 83,201, 104,177,
                126,171, 153,181, 178,203, 194,220, 217,226, 241,211, 237,190, 214,174,
                183,155, 148,143, 119,140, 85,150, 51,163, 28,176)
                : Points(28,172, 22,197, 36,220, 51,223, 61,204, 72,187, 100,164,
                    124,159, 151,170, 175,194, 194,230, 211,237, 229,225, 230,206,
                    212,182, 188,158, 164,143, 139,131, 109,134, 82,143, 58,153);
            Fill(pixels,stem,gold);
            Fill(pixels,hat,cap);
            for (int i = 0; i < 7; i++)
            {
                float x = 57 + i * 24;
                Stroke(pixels,new Vector2(128+(x-128)*0.25f,149),new Vector2(x,178+Mathf.Abs(x-128)*0.25f),2,gills,hat);
            }
            for (int i = 0; i < hat.Length-1 && i < (variant == 0 ? 11 : 13); i++)
                Stroke(pixels,hat[i],hat[i+1],3,rim,hat);
            texture.SetPixels(pixels); texture.Apply();
            return texture;
        }

        private static Vector2[] Points(params float[] values)
        {
            var points = new Vector2[values.Length/2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(values[i*2],values[i*2+1]);
            return points;
        }

        private static void Fill(Color[] pixels, Vector2[] polygon, Color color)
        {
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
                if (Inside(new Vector2(x+0.5f,y+0.5f),polygon)) pixels[y*256+x] = color;
        }

        private static void Stroke(Color[] pixels, Vector2 a, Vector2 b, float width, Color color, Vector2[] mask)
        {
            for (int y = Mathf.Max(0,(int)Mathf.Min(a.y,b.y)-4); y <= Mathf.Min(255,(int)Mathf.Max(a.y,b.y)+4); y++)
                for (int x = Mathf.Max(0,(int)Mathf.Min(a.x,b.x)-4); x <= Mathf.Min(255,(int)Mathf.Max(a.x,b.x)+4); x++)
                {
                    Vector2 point = new Vector2(x+0.5f,y+0.5f);
                    Vector2 closest = a + (b-a) * Mathf.Clamp01(Vector2.Dot(point-a,b-a) / (b-a).sqrMagnitude);
                    if (Vector2.Distance(point,closest) <= width && Inside(point,mask)) pixels[y*256+x] = color;
                }
        }

        private static bool Inside(Vector2 point, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length-1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x) inside = !inside;
            }
            return inside;
        }
    }
}

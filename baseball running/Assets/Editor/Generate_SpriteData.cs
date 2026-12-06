using Codice.CM.Client.Differences;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class GenerateSpriteData
{
    //priority - 0~19 기본 메뉴
    [MenuItem("Jobs/Generate Sprite Data %#F10", priority=2)]
    public static void Generate()
    {
        Texture2D[] textures = Selection.GetFiltered<Texture2D>(SelectionMode.Assets);
        if(textures.Length < 1)
        {
            Debug.LogWarning("선택한 텍스처 없음");
            return;
        }


        List<Sprite> sprites = new List<Sprite>();
        ImportSprites(sprites, textures);

        CreateAnimationClip(sprites);
        CreateCollisionObject(sprites);

        ChangeSettings(textures);
        AssetDatabase.Refresh();
    }

    private static void ImportSprites(List<Sprite> sprites, Texture2D[] textures)
    {
        foreach (Texture2D texture in textures)
        {
            string assetPath = AssetDatabase.GetAssetPath(texture);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if(importer == null)
            {
                Debug.LogWarning($"TextureImport 로딩 실패 : {assetPath}");

                continue;
            }

            
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.isReadable = true;

            //Texture Importer Settings
            { 
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                importer.SetTextureSettings(settings);
            }

            importer.SaveAndReimport();

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            sprites.Add(sprite);
        }

        sprites.Sort((x, y) => x.name.CompareTo(y.name));
    }

    private static void CreateAnimationClip(List<Sprite> sprites)
    {
        AnimationClip clip = new AnimationClip();
        clip.frameRate = 12.0f;

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Count];
        for (int i = 0; i < sprites.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe();
            keyframes[i].time = i / clip.frameRate;
            keyframes[i].value = sprites[i];
        }

        EditorCurveBinding curveBinding = new EditorCurveBinding();
        curveBinding.type = typeof(SpriteRenderer);
        curveBinding.path = "";
        curveBinding.propertyName = "m_Sprite";

        AnimationUtility.SetObjectReferenceCurve(clip, curveBinding, keyframes);


        string name = sprites[0].name;
        int index = name.LastIndexOf("_");
        name = name.Substring(0, index);

        string animSavePath = "Assets/Animations/";
        string animFile = animSavePath + name + ".anim";

        AssetDatabase.CreateAsset(clip, animFile);
        AssetDatabase.SaveAssets();

        Debug.Log($"<color=green>총 {sprites.Count} 프레임의 {name}.anim 파일 생성</color>");
    }
    
    private static void CreateCollisionObject(List<Sprite> sprites)
    {
        ColliderData data = ScriptableObject.CreateInstance<ColliderData>();

        foreach (Sprite sprite in sprites)
        {
            Texture2D texture = sprite.texture; //Texture : Sprite, 1 : n
            Color[] pixels = texture.GetPixels();

            
            int width = (int)sprite.rect.width;
            int height = (int)sprite.rect.height;


            int minX = width;
            int maxX = 0;
            int minY = height;
            int maxY = 0;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color pixel = pixels[y * width + x];

                    if (pixel.a > 0.1f)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;

                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }//if(pixel.a)
                }
            }//for(y)


            Rect rect = new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
            
            float ppu = sprite.pixelsPerUnit;
            Vector2 size = new Vector2(rect.width / ppu, rect.height / ppu);

            Vector2 offset;
            offset.x = (rect.center.x - sprite.pivot.x) / ppu;
            offset.y = (rect.center.y - sprite.pivot.y) / ppu;


            HitboxData hitbox;
            hitbox.sprite = sprite;
            hitbox.offset = offset;
            hitbox.size = size;

            data.AddHitBox(hitbox);
        }


        string name = sprites[0].name;
        int index = name.LastIndexOf("_");
        name = name.Substring(0, index);

        string path = "Assets/Resources/Animations/";
        string file = path + name + ".asset";

        AssetDatabase.CreateAsset(data, file);
        AssetDatabase.SaveAssets();

        Debug.Log($"<color=green>총 {sprites.Count} 프레임의 {name}.asset 파일 생성</color>");
    }

    private static void ChangeSettings(Texture2D[] textures)
    {
        foreach (Texture2D texture in textures)
        {
            string assetPath = AssetDatabase.GetAssetPath(texture);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"TextureImport 로딩 실패 : {assetPath}");

                continue;
            }


            importer.isReadable = false;

            importer.SaveAndReimport();
        }
    }
}

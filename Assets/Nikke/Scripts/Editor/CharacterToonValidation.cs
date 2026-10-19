using System;
using UnityEditor;
using UnityEngine;
using UnityEditor.Rendering;

namespace Nikke.Editor
{
    public static class CharacterToonValidation
    {
        [MenuItem("Nikke/Validate Character Toon Materials")]
        public static void Validate()
        {
            var shader = Shader.Find("Nikke/URP/Character Toon");
            if (shader == null) throw new InvalidOperationException("Character toon shader not found.");
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Nikke/Materials" }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.shader != shader) throw new InvalidOperationException("Unexpected shader: " + material.name);
                if (material.GetTexture("_BaseMap") == null) throw new InvalidOperationException("Missing texture: " + material.name);
                for (int pass = 0; pass < material.passCount; pass++)
                    ShaderUtil.CompilePass(material, pass, true);
                count++;
            }
            foreach (var message in ShaderUtil.GetShaderMessages(shader))
                if (message.severity == ShaderCompilerMessageSeverity.Error)
                    throw new InvalidOperationException(message.message);
            Debug.Log("Character toon validation passed: " + count + " materials; all shader passes compiled.");
        }
    }
}


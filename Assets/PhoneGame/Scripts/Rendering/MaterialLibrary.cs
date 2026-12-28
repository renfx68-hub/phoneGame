using UnityEngine;
using UnityEngine.Rendering;

namespace PhoneGame
{
    public static class MaterialLibrary
    {
        static Shader shader;
        static Material opaque, emissive, water;

        static Shader GetShader()
        {
            if (shader == null) shader = Resources.Load<Shader>("Shaders/PGVertexColor");
            if (shader == null) shader = Shader.Find("PhoneGame/VertexColorLit");
            if (shader == null) Debug.LogError("[PhoneGame] Shader PhoneGame/VertexColorLit not found.");
            return shader;
        }

        public static Material Opaque
        {
            get
            {
                if (opaque == null) opaque = new Material(GetShader()) { name = "PG_Opaque" };
                return opaque;
            }
        }

        public static Material Emissive
        {
            get
            {
                if (emissive == null)
                {
                    emissive = new Material(GetShader()) { name = "PG_Emissive" };
                    emissive.SetFloat("_Emission", 1.0f);
                }
                return emissive;
            }
        }

        public static Material Water
        {
            get
            {
                if (water == null)
                {
                    water = new Material(GetShader()) { name = "PG_Water" };
                    water.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    water.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    water.SetFloat("_ZWrite", 0f);
                    water.SetFloat("_Emission", 0.15f);
                    water.renderQueue = 3000;
                }
                return water;
            }
        }
    }
}

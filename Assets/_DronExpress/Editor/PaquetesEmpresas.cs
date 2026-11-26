#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// DronExpress → 8. Crear paquetes de comida y correo
/// Crea el material y el prefab de cada paquete a partir de su textura (Textures/Paquetes/Caja_X.png).
/// Los prefabs van a Resources/Paquetes y el almacén los carga solo (no hay que tocar escenas).
/// </summary>
public static class PaquetesEmpresas
{
    private const string Raiz = "Assets/_DronExpress";

    // Nombre del paquete y su tamaño en metros (la caja mediana de Amazon mide unos 1,4 m).
    private static readonly (string nombre, Vector3 tamano)[] Paquetes =
    {
        ("Comida", new Vector3(1.1f, 1.1f, 1.1f)),   // mochila térmica de comida a domicilio
        ("Correo", new Vector3(1.4f, 1.1f, 1.1f)),   // paquete postal
    };

    [MenuItem("DronExpress/8. Crear paquetes de comida y correo", false, 8)]
    public static void Crear()
    {
        CrearCarpeta(Raiz, "Resources");
        CrearCarpeta(Raiz + "/Resources", "Paquetes");
        CrearCarpeta(Raiz + "/Materiales", "Paquetes");

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        string resumen = "";
        foreach (var p in Paquetes)
        {
            Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Raiz}/Textures/Paquetes/Caja_{p.nombre}.png");
            if (textura == null)
            {
                resumen += $"• {p.nombre}: falta la textura\n";
                continue;
            }

            string rutaMat = $"{Raiz}/Materiales/Paquetes/Caja_{p.nombre}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, rutaMat);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", textura);
            mat.mainTexture = textura;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);

            GameObject caja = GameObject.CreatePrimitive(PrimitiveType.Cube);
            caja.name = "Paquete_" + p.nombre;
            caja.tag = "Paquete";
            caja.transform.localScale = p.tamano;
            caja.GetComponent<MeshRenderer>().sharedMaterial = mat;
            caja.AddComponent<Rigidbody>().mass = 1f;

            PrefabUtility.SaveAsPrefabAsset(caja, $"{Raiz}/Resources/Paquetes/Paquete_{p.nombre}.prefab");
            Object.DestroyImmediate(caja);
            resumen += $"• Paquete_{p.nombre}\n";
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("DronExpress", "Paquetes creados en Resources/Paquetes:\n\n" + resumen, "Vale");
    }

    private static void CrearCarpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre))
            AssetDatabase.CreateFolder(padre, nombre);
    }
}
#endif

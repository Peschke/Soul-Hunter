#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Herramienta de editor: crea las escenas Menu, GameOver y Victoria
// con su Canvas, textos y botones ya conectados a los scripts,
// y las registra en el Scene List (Menu primera).
//
// Uso: menú superior  Soul Hunter → Crear escenas Menu, GameOver y Victoria
// Este script va en la carpeta Assets/Editor y NO se incluye en el juego final.
public static class CrearEscenasPartida
{
    private const string CarpetaEscenas = "Assets/Scenes";

    private static readonly Color ColorFondo = new Color(0.08f, 0.07f, 0.10f);
    private static readonly Color ColorBoton = new Color(0.20f, 0.18f, 0.24f);
    private static readonly Color ColorPanel = new Color(0f, 0f, 0f, 0.85f);

    [MenuItem("Soul Hunter/Crear escenas Menu, GameOver y Victoria")]
    public static void CrearTodo()
    {
        // TextMeshPro necesita sus recursos importados para tener fuente
        if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
        {
            EditorUtility.DisplayDialog("Falta TextMeshPro",
                "Primero hay que importar los recursos de TextMeshPro.\n\n" +
                "Se abrirá la ventana: presiona 'Import TMP Essentials' y luego vuelve a ejecutar " +
                "Soul Hunter → Crear escenas Menu, GameOver y Victoria.", "OK");
            EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");
            return;
        }

        // Guardar la escena abierta antes de cambiar de escena
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (!Directory.Exists(CarpetaEscenas)) Directory.CreateDirectory(CarpetaEscenas);

        List<string> creadas = new List<string>();
        List<string> omitidas = new List<string>();

        CrearSiNoExiste("Menu", ConstruirMenu, creadas, omitidas);
        CrearSiNoExiste("GameOver", () => ConstruirPantallaFinal("GAME OVER", new Color(0.85f, 0.25f, 0.25f)), creadas, omitidas);
        CrearSiNoExiste("Victoria", () => ConstruirPantallaFinal("¡VICTORIA!", new Color(0.95f, 0.80f, 0.30f)), creadas, omitidas);

        RegistrarEnSceneList();

        EditorSceneManager.OpenScene(CarpetaEscenas + "/Menu.unity");

        string mensaje = "Escenas creadas: " + (creadas.Count > 0 ? string.Join(", ", creadas) : "ninguna");
        if (omitidas.Count > 0)
        {
            mensaje += "\nYa existían (no se tocaron): " + string.Join(", ", omitidas);
        }
        mensaje += "\n\nScene List actualizado con Menu en primer lugar.";
        EditorUtility.DisplayDialog("Listo", mensaje, "OK");
    }

    // ---------------------------------------------------------------- escenas

    private static void CrearSiNoExiste(string nombre, System.Action construir, List<string> creadas, List<string> omitidas)
    {
        string ruta = CarpetaEscenas + "/" + nombre + ".unity";
        if (File.Exists(ruta))
        {
            omitidas.Add(nombre);
            return;
        }

        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        ConfigurarCamara();
        construir();
        EditorSceneManager.SaveScene(escena, ruta);
        creadas.Add(nombre);
    }

    private static void ConstruirMenu()
    {
        Transform canvas = CrearCanvas();

        // GameManager persistente + script del menú
        GameObject gm = new GameObject("GameManager");
        gm.AddComponent<GameManager>();
        MenuPrincipal menu = gm.AddComponent<MenuPrincipal>();

        CrearTexto(canvas, "Titulo", "SOUL HUNTER", 110, new Vector2(0, 280), new Vector2(1400, 180), Color.white);

        Button jugar = CrearBoton(canvas, "BotonJugar", "Jugar", new Vector2(0, 60));
        Button instrucciones = CrearBoton(canvas, "BotonInstrucciones", "Instrucciones", new Vector2(0, -70));
        Button salir = CrearBoton(canvas, "BotonSalir", "Salir", new Vector2(0, -200));

        // Panel de instrucciones (empieza oculto)
        GameObject panel = CrearPanel(canvas, "PanelInstrucciones");
        CrearTexto(panel.transform, "TituloInstrucciones", "Instrucciones", 70, new Vector2(0, 330), new Vector2(1200, 120), Color.white);
        CrearTexto(panel.transform, "TextoInstrucciones",
            "Moverse: A / D  o  flechas\n" +
            "Saltar: Espacio\n" +
            "Agacharse: C\n" +
            "Atacar: clic izquierdo  o  Enter\n" +
            "Dash: Shift izquierdo\n" +
            "Colgarse de un borde y presionar arriba para subir\n\n" +
            "Llega a la meta de cada nivel sin quedarte sin vidas.",
            40, new Vector2(0, 20), new Vector2(1300, 500), Color.white);
        Button cerrar = CrearBoton(panel.transform, "BotonCerrar", "Cerrar", new Vector2(0, -340));
        panel.SetActive(false);
        menu.panelInstrucciones = panel;

        // Conexiones On Click ()
        UnityEventTools.AddPersistentListener(jugar.onClick, new UnityAction(menu.Jugar));
        UnityEventTools.AddPersistentListener(instrucciones.onClick, new UnityAction(menu.MostrarInstrucciones));
        UnityEventTools.AddPersistentListener(salir.onClick, new UnityAction(menu.Salir));
        UnityEventTools.AddPersistentListener(cerrar.onClick, new UnityAction(menu.OcultarInstrucciones));

        EditorUtility.SetDirty(menu);
    }

    private static void ConstruirPantallaFinal(string titulo, Color colorTitulo)
    {
        Transform canvas = CrearCanvas();

        GameObject controlador = new GameObject("PantallaFinal");
        PantallaFinal pantalla = controlador.AddComponent<PantallaFinal>();

        CrearTexto(canvas, "Titulo", titulo, 120, new Vector2(0, 220), new Vector2(1400, 200), colorTitulo);
        Button reintentar = CrearBoton(canvas, "BotonReintentar", "Reintentar", new Vector2(0, -20));
        Button menu = CrearBoton(canvas, "BotonMenu", "Menú", new Vector2(0, -150));

        UnityEventTools.AddPersistentListener(reintentar.onClick, new UnityAction(pantalla.Reintentar));
        UnityEventTools.AddPersistentListener(menu.onClick, new UnityAction(pantalla.VolverAlMenu));

        EditorUtility.SetDirty(pantalla);
    }

    // ---------------------------------------------------------------- UI

    private static void ConfigurarCamara()
    {
        Camera camara = Camera.main;
        if (camara == null) return;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = ColorFondo;
        camara.orthographic = true;
    }

    private static Transform CrearCanvas()
    {
        GameObject canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.layer = LayerMask.NameToLayer("UI");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler escalador = canvasGO.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;

        // El proyecto usa el Input System nuevo, por eso InputSystemUIInputModule
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        return canvasGO.transform;
    }

    private static GameObject CrearPanel(Transform padre, string nombre)
    {
        GameObject panel = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        panel.layer = LayerMask.NameToLayer("UI");
        panel.transform.SetParent(padre, false);

        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        panel.GetComponent<Image>().color = ColorPanel;
        return panel;
    }

    private static TextMeshProUGUI CrearTexto(Transform padre, string nombre, string texto, float tamano,
                                             Vector2 posicion, Vector2 tamanoCaja, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(padre, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamanoCaja;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = texto;
        tmp.fontSize = tamano;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CrearBoton(Transform padre, string nombre, string texto, Vector2 posicion)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(padre, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = posicion;
        rt.sizeDelta = new Vector2(420, 100);

        go.GetComponent<Image>().color = ColorBoton;

        Button boton = go.GetComponent<Button>();
        ColorBlock colores = boton.colors;
        colores.highlightedColor = new Color(1f, 1f, 1f, 1f);
        colores.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        boton.colors = colores;

        TextMeshProUGUI etiqueta = CrearTexto(go.transform, "Texto", texto, 48, Vector2.zero, Vector2.zero, Color.white);
        RectTransform rtTexto = etiqueta.GetComponent<RectTransform>();
        rtTexto.anchorMin = Vector2.zero;
        rtTexto.anchorMax = Vector2.one;
        rtTexto.offsetMin = Vector2.zero;
        rtTexto.offsetMax = Vector2.zero;

        return boton;
    }

    // ---------------------------------------------------------------- Scene List

    private static void RegistrarEnSceneList()
    {
        // Orden deseado; las que no existan se saltan.
        string[] orden = { "Menu", "Nivel1", "Nivel2", "GameOver", "Victoria" };

        List<EditorBuildSettingsScene> lista = new List<EditorBuildSettingsScene>();
        HashSet<string> agregadas = new HashSet<string>();

        foreach (string nombre in orden)
        {
            string ruta = CarpetaEscenas + "/" + nombre + ".unity";
            if (File.Exists(ruta))
            {
                lista.Add(new EditorBuildSettingsScene(ruta, true));
                agregadas.Add(ruta);
            }
        }

        // Se mantienen al final las escenas que ya estaban registradas (por ejemplo SampleScene)
        foreach (EditorBuildSettingsScene existente in EditorBuildSettings.scenes)
        {
            if (!agregadas.Contains(existente.path) && File.Exists(existente.path))
            {
                lista.Add(existente);
                agregadas.Add(existente.path);
            }
        }

        EditorBuildSettings.scenes = lista.ToArray();
    }
}
#endif

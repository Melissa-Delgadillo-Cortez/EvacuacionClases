using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>Interfaz del juego creada por código: vida, misiones, tiempo, mensajes y pantalla de resultados.</summary>
public class Hud : MonoBehaviour
{
    // Acceso global a la interfaz.
    public static Hud I;
    Font font;
    // Los textos de la pantalla: misiones, reloj, mensajes, indicación E, estado, resultados.
    Text txtMissions, txtTimer, txtMsg, txtPrompt, txtExt, txtStatus, txtResults, txtTitle;
    // Barras y capas de color: vida, extintor, oscurecimiento por humo, destello rojo de daño y fundido inicial.
    Image healthFill, extFill, smoke, flash, fade;
    // Paneles: pantalla de resultados, barra del extintor y pantalla de bienvenida.
    GameObject results, extGroup, startPanel;
    // Cuánto tiempo queda el mensaje en pantalla y la hora de inicio (para el fundido).
    float msgT, t0;

    // Crea toda la interfaz por código al empezar.
    void Awake()
    {
        I = this;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Build();
        t0 = Time.unscaledTime;
    }

    // Ayudante: crea un objeto de interfaz con su posición y tamaño.
    RectTransform Rt(string n, Transform parent, Vector2 amin, Vector2 amax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        GameObject g = new GameObject(n, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        RectTransform r = g.GetComponent<RectTransform>();
        r.anchorMin = amin; r.anchorMax = amax; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
        return r;
    }

    // Ayudante: crea un texto con sombra para que se lea sobre cualquier fondo.
    Text T(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fs, TextAnchor al, Color c)
    {
        RectTransform r = Rt(n, parent, anchor, anchor, anchor, pos, size);
        Text t = r.gameObject.AddComponent<Text>();
        t.font = font; t.fontSize = fs; t.alignment = al; t.color = c; t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        Shadow s = r.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.9f); s.effectDistance = new Vector2(1.5f, -1.5f);
        t.raycastTarget = false;
        return t;
    }

    // Ayudante: crea un rectángulo de color.
    Image Img(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
    {
        RectTransform r = Rt(n, parent, anchor, anchor, anchor, pos, size);
        Image i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return i;
    }

    // Ayudante: crea un rectángulo que cubre toda la pantalla.
    Image Full(string n, Transform parent, Color c)
    {
        RectTransform r = Rt(n, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return i;
    }

    // Construye cada elemento: humo, daño, barra de vida, extintor, misiones, reloj, mensajes, mira, resultados, bienvenida y fundido.
    void Build()
    {
        GameObject cg = new GameObject("HUD");
        cg.transform.SetParent(transform, false);
        Canvas cv = cg.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 10;
        CanvasScaler cs = cg.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720);
        cg.AddComponent<GraphicRaycaster>();
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
        }
        Transform root = cg.transform;
        smoke = Full("Humo", root, new Color(0.12f, 0.12f, 0.13f, 0f));
        flash = Full("Daño", root, new Color(0.8f, 0f, 0f, 0f));

        Vector2 BL = new Vector2(0, 0), TL = new Vector2(0, 1), TR = new Vector2(1, 1), BC = new Vector2(0.5f, 0), C = new Vector2(0.5f, 0.5f), TC = new Vector2(0.5f, 1), BR = new Vector2(1, 0);
        Img("VidaFondo", root, BL, new Vector2(20, 20), new Vector2(260, 24), new Color(0, 0, 0, 0.6f)).rectTransform.pivot = new Vector2(0, 0);
        healthFill = Img("VidaRelleno", root, BL, new Vector2(22, 22), new Vector2(256, 20), Color.green);
        healthFill.rectTransform.pivot = new Vector2(0, 0);
        healthFill.type = Image.Type.Filled; healthFill.fillMethod = Image.FillMethod.Horizontal;
        Text vl = T("VidaTxt", root, BL, new Vector2(20, 48), new Vector2(260, 24), 16, TextAnchor.LowerLeft, Color.white); vl.text = "VIDA";
        vl.rectTransform.pivot = new Vector2(0, 0);
        txtStatus = T("Estado", root, BL, new Vector2(20, 76), new Vector2(500, 30), 18, TextAnchor.LowerLeft, new Color(1f, 0.9f, 0.4f));
        txtStatus.rectTransform.pivot = new Vector2(0, 0);

        extGroup = new GameObject("Extintor", typeof(RectTransform)); extGroup.transform.SetParent(root, false);
        RectTransform er = extGroup.GetComponent<RectTransform>(); er.anchorMin = er.anchorMax = BR; er.pivot = BR; er.anchoredPosition = new Vector2(-20, 20); er.sizeDelta = new Vector2(220, 56);
        Image eb = extGroup.AddComponent<Image>(); eb.color = new Color(0, 0, 0, 0.6f);
        Img("CargaFondo", extGroup.transform, BL, new Vector2(6, 6), new Vector2(208, 22), new Color(0.25f, 0.05f, 0.05f, 0.9f)).rectTransform.pivot = new Vector2(0, 0);   // parte vacía de la barra
        extFill = Img("Carga", extGroup.transform, BL, new Vector2(8, 8), new Vector2(204, 18), new Color(0.2f, 0.9f, 1f));
        extFill.rectTransform.pivot = new Vector2(0, 0); extFill.type = Image.Type.Filled; extFill.fillMethod = Image.FillMethod.Horizontal;
        txtExt = T("ExtTxt", extGroup.transform, new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(210, 24), 14, TextAnchor.UpperCenter, Color.white);
        txtExt.text = "EXTINTOR (clic izquierdo)";
        extGroup.SetActive(false);

        txtMissions = T("Misiones", root, TL, new Vector2(20, -20), new Vector2(520, 200), 18, TextAnchor.UpperLeft, Color.white);
        txtMissions.rectTransform.pivot = new Vector2(0, 1);
        txtTimer = T("Tiempo", root, TR, new Vector2(-20, -20), new Vector2(420, 70), 22, TextAnchor.UpperRight, Color.white);
        txtTimer.rectTransform.pivot = new Vector2(1, 1);
        txtMsg = T("Mensaje", root, TC, new Vector2(0, -90), new Vector2(900, 90), 24, TextAnchor.UpperCenter, new Color(1f, 0.95f, 0.5f));
        txtMsg.rectTransform.pivot = new Vector2(0.5f, 1);
        txtPrompt = T("Prompt", root, C, new Vector2(0, -50), new Vector2(700, 40), 22, TextAnchor.MiddleCenter, Color.white);
        Image dot = Img("Mira", root, C, Vector2.zero, new Vector2(6, 6), new Color(1, 1, 1, 0.8f));

        results = new GameObject("Resultados", typeof(RectTransform)); results.transform.SetParent(root, false);
        RectTransform rr = results.GetComponent<RectTransform>(); rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = rr.offsetMax = Vector2.zero;
        Image rb = results.AddComponent<Image>(); rb.color = new Color(0, 0, 0, 0.85f);
        txtTitle = T("Titulo", results.transform, C, new Vector2(0, 220), new Vector2(1000, 90), 56, TextAnchor.MiddleCenter, Color.white);
        txtResults = T("Detalle", results.transform, C, new Vector2(0, 10), new Vector2(900, 400), 22, TextAnchor.MiddleCenter, Color.white);
        RectTransform br = Rt("Reiniciar", results.transform, C, C, C, new Vector2(0, -230), new Vector2(360, 60));
        Image bi = br.gameObject.AddComponent<Image>(); bi.color = new Color(0.15f, 0.45f, 0.85f);
        Button b = br.gameObject.AddComponent<Button>(); b.targetGraphic = bi; b.onClick.AddListener(Restart);
        Text bt = T("Txt", br, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 60), 26, TextAnchor.MiddleCenter, Color.white);
        bt.text = "REINICIAR (tecla R)";
        results.SetActive(false);

        // Pantalla de bienvenida (estado Inicio).
        // pantalla de bienvenida (estado Inicio): se oculta al pulsar Enter
        startPanel = new GameObject("Inicio", typeof(RectTransform)); startPanel.transform.SetParent(root, false);
        RectTransform sr = startPanel.GetComponent<RectTransform>(); sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;
        startPanel.AddComponent<Image>().color = new Color(0, 0, 0, 0.78f);
        Text st = T("TituloInicio", startPanel.transform, C, new Vector2(0, 190), new Vector2(1100, 90), 52, TextAnchor.MiddleCenter, Color.white);
        st.text = "SIMULACRO DE INCENDIO EN LA FICCT";
        Text sd = T("DetalleInicio", startPanel.transform, C, new Vector2(0, 10), new Vector2(950, 300), 26, TextAnchor.MiddleCenter, new Color(0.9f, 0.95f, 1f));
        sd.text = "Estás en el piso 2. Explora con calma, pero mantente atento:\nen cualquier momento puede empezar un incendio.\n\nBusca el pulsador de alarma (caja roja) y actívalo con E.\nTambién puedes tomar un CPU (E) y lanzarlo al fuego: clic derecho o G (Q lo suelta).\nAyuda a las personas atrapadas y sal al punto de encuentro del patio.\n\nMover: W A S D     Mirar: mouse     Correr: Shift     Agacharse: C     Usar: E";
        Text sb = T("EnterInicio", startPanel.transform, C, new Vector2(0, -230), new Vector2(900, 60), 34, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.4f));
        sb.text = "Pulsa ENTER para empezar";

        fade = Full("Fundido", root, Color.black);
    }

    // Oculta la bienvenida al pulsar Enter.
    public void HideStart() { if (startPanel != null) startPanel.SetActive(false); }

    // Muestra un mensaje grande arriba por unos segundos.
    public void Msg(string s, float secs = 4f) { txtMsg.text = s; msgT = secs; }
    // Muestra el texto de ayuda 'E: ...' en el centro.
    public void Prompt(string s) { txtPrompt.text = s; }

    // Cada cuadro actualiza lo que se ve: vida, extintor, humo, misiones y el reloj (cuenta regresiva tras la alarma). R reinicia al terminar.
    void Update()
    {
        GameManager gm = GameManager.I; PlayerController p = PlayerController.I;
        if (gm == null || p == null) return;
        fade.color = new Color(0, 0, 0, Mathf.Clamp01(1f - (Time.unscaledTime - t0) / 1.5f));
        if (msgT > 0) { msgT -= Time.unscaledDeltaTime; if (msgT <= 0) txtMsg.text = ""; }

        healthFill.fillAmount = Mathf.Clamp01(p.health / 100f);
        healthFill.color = Color.Lerp(Color.red, Color.green, p.health / 100f);
        extGroup.SetActive(p.hasExtinguisher);
        if (p.hasExtinguisher)
        {
            // La barra se vacía de derecha a izquierda y cambia de color: cian (lleno) -> naranja (mitad) -> rojo (casi vacío); parpadea con poca carga.
            float ec = Mathf.Clamp01(p.extCharge / 100f);
            extFill.fillAmount = ec;
            Color ecol = ec > 0.5f ? Color.Lerp(new Color(1f, 0.6f, 0.1f), new Color(0.2f, 0.9f, 1f), (ec - 0.5f) / 0.5f) : Color.Lerp(new Color(1f, 0.1f, 0.05f), new Color(1f, 0.6f, 0.1f), ec / 0.5f);
            if (ec < 0.25f) ecol.a = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 10f);
            extFill.color = ecol;
            txtExt.text = ec <= 0f ? "EXTINTOR VACÍO (Q: tirarlo)" : "EXTINTOR  " + Mathf.CeilToInt(p.extCharge) + "%";
        }

        string st = "";
        if (p.crouching) st = "AGACHADO";
        if (p.smokeDensity > 0.15f) st += (st != "" ? "   " : "") + (p.crouching ? "Hay humo: sigue agachado" : "¡HUMO! Agáchate (C o Ctrl)");
        txtStatus.text = st;
        smoke.color = new Color(0.12f, 0.12f, 0.13f, Mathf.Clamp(p.smokeVision, 0f, 0.85f));
        flash.color = new Color(0.8f, 0f, 0f, Mathf.Clamp01(p.damageFlash) * 0.5f);

        string m = "MISIONES\n";
        foreach (GameManager.Mission mi in gm.missions) m += (mi.done ? "[X] " : "[  ] ") + mi.text + "\n";
        m += "Salvados: " + gm.savedByPlayer + "   Evacuados: " + gm.evacuatedNpc + "/" + gm.totalNpc;
        txtMissions.text = m;
        if (gm.phase == GameManager.Phase.Inicio) { txtTimer.text = ""; }
        else if (gm.phase == GameManager.Phase.Normal) { txtTimer.text = "Todo tranquilo\n" + Fmt(gm.elapsed); txtTimer.color = Color.white; }
        else { float left = Mathf.Max(0, gm.timeLimitAfterAlarm - (gm.elapsed - gm.alarmAt)); txtTimer.text = "¡ALARMA DE INCENDIO!\nQueda " + Fmt(left); txtTimer.color = new Color(1f, 0.35f, 0.3f); }
        if (gm.phase == GameManager.Phase.Terminado && Input.GetKeyDown(KeyCode.R)) Restart();
    }

    // Convierte segundos a formato mm:ss.
    public static string Fmt(float s) { int i = Mathf.FloorToInt(s); return (i / 60).ToString("00") + ":" + (i % 60).ToString("00"); }

    // Muestra la pantalla final: título verde si fue exitoso o rojo si falló, con el resumen.
    public void ShowResults(bool ok, string reason, string body)
    {
        results.SetActive(true);
        txtTitle.text = ok ? "SIMULACRO EXITOSO" : "SIMULACRO FALLIDO";
        txtTitle.color = ok ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.4f, 0.35f);
        txtResults.text = reason + "\n\n" + body;
        Prompt("");
    }

    // Recarga la escena para empezar de nuevo.
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}

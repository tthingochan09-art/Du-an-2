using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class IronDepthInterface
{
    private static readonly Color32 Plate = new Color32(12, 23, 31, 252);
    private static readonly Color32 Steel = new Color32(39, 59, 70, 255);
    private static readonly Color32 Ice = new Color32(213, 237, 239, 255);
    private static readonly Color32 Cyan = new Color32(119, 222, 231, 255);
    private static readonly Color32 Amber = new Color32(241, 183, 103, 255);
    private static readonly Color32 Muted = new Color32(151, 174, 188, 255);
    private static readonly Color[] WireColors = {
        new Color32(130,208,222,255), new Color32(253,176,103,255), new Color32(192,151,230,255),
        new Color32(140,210,170,255), new Color32(246,128,117,255), new Color32(216,195,140,255)
    };

    private readonly IronDepthMission mission;
    private readonly TMP_Text objectives, tools, prompt, notice, status, hint, mode, spare;
    private readonly RectTransform mapPlayer, mapStart, mapEnd, mapObjective, socketSpace;
    private readonly IronDepthWireGraphic wires;
    private readonly IronDepthDocumentLayout documentLayout;
    private readonly List<TMP_Text> sources = new List<TMP_Text>();
    private readonly List<TMP_Text> destinations = new List<TMP_Text>();
    private readonly List<Vector2> sourceEnds = new List<Vector2>();
    private readonly List<Vector2> destinationEnds = new List<Vector2>();
    private readonly RectTransform questFrame;
    private readonly CanvasGroup hudOpacity;
    private readonly GameObject crosshair;
    private readonly Button wireHint;
    private int dragging = -1;
    private int dragPointer;
    private bool passedDragThreshold;
    private bool routingEnabled;
    private Vector2 dragPosition;
    private GameDifficulty choice = GameDifficulty.Normal;

    public GameObject Setup { get; }
    public GameObject Panel { get; }
    public GameObject Document { get; }
    public GameObject Pause { get; }
    public GameObject ActiveModal { get; private set; }

    public IronDepthInterface(Transform canvas, GameObject settings, IronDepthMission mission)
    {
        this.mission = mission;
        var hud = Rect(canvas, "SharedGameplayHUD", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        hud.anchorMax = Vector2.one;
        hudOpacity = hud.gameObject.AddComponent<CanvasGroup>();
        var topLeft = new Vector2(0, 1);
        var topRight = Vector2.one;
        var zero = Vector2.zero;
        var half = Vector2.one * .5f;
        var map = Frame(hud, "Minimap", topLeft, topLeft, new Vector2(25,-25), new Vector2(232,196));
        Label(map, "IRON DEPTH / ROUTE", 11, -7, 212, 26, 17, Cyan);
        var graph = Frame(map, "Tunnel schematic", topLeft, topLeft, new Vector2(11,-39), new Vector2(210,131), Steel);
        Bar(graph, "Main tunnel", 17, -60, 176, 14, new Color32(87,123,135,255));
        Bar(graph, "Storage spur", 62, -77, 33, 25, new Color32(87,123,135,255));
        Bar(graph, "Power room spur", 105, -36, 31, 23, new Color32(87,123,135,255));
        Bar(graph, "Blast door", 140,-58,3,18,Amber);
        Label(graph,"START",11,-29,51,20,12,Ice);
        Label(graph,"END",157,-29,42,20,12,Ice,TextAlignmentOptions.Right);
        mapStart = Dot(graph,"Start", Ice);
        mapEnd = Dot(graph,"End", new Color32(162,199,249,255));
        mapObjective = Dot(graph,"Objective", Amber);
        mapPlayer = Dot(graph,"Player", Cyan, 15);
        Label(map, "Cyan player   /   Amber objective", 11,-171,213,20,13,Muted);
        questFrame = Frame(hud,"QuestUI",topRight,topRight,new Vector2(-25,-25),new Vector2(396,219));
        Label(questFrame,"RESTORE THE IRON DEPTH POWER GRID",15,-10,366,31,17,Ice);
        Bar(questFrame,"Divider",15,-51,366,1,Steel);
        objectives = Label(questFrame,"",15,-64,366,145,18,Ice);
        objectives.alignment = TextAlignmentOptions.TopLeft;
        var inventory = Frame(hud,"Tools HUD",zero,zero,new Vector2(25,25),new Vector2(346,71));
        Label(inventory,"MAINTENANCE KIT",14,-8,320,23,17,Cyan);
        tools = Label(inventory,"",14,-33,320,30,18,Ice);
        crosshair = Frame(hud,"Crosshair",half,half,zero,new Vector2(4,4),Ice).gameObject;
        var promptPlate = Frame(hud,"Interaction",new Vector2(.5f,.27f),half,zero,new Vector2(400,42));
        prompt = Label(promptPlate,"",10,-2,380,38,20,Ice,TextAlignmentOptions.Center);
        promptPlate.gameObject.SetActive(false);
        var toast = Frame(hud,"Notice",new Vector2(1,1),topRight,new Vector2(-25,-255),new Vector2(396,38));
        notice = Label(toast,"",10,0,376,38,17,Cyan,TextAlignmentOptions.Center);
        toast.gameObject.SetActive(false);

        var setup = Modal(canvas,"Mission Setup",620,470,out var setupCard);
        Setup = setup.gameObject;
        var setupHeading = Label(setupCard,"THE IRON DEPTH",38,-35,544,70,40,Ice);
        Label(setupCard,"Select a service procedure",38,-108,544,37,22,PopupPresentation.Ash,TextAlignmentOptions.Center);
        var easy = Button(setupCard,"Easy · 4 leads, 1 fault",38,-158,544,50,() => Select(GameDifficulty.Easy));
        var normal = Button(setupCard,"Normal · 6 leads, 2 faults",38,-223,544,50,() => Select(GameDifficulty.Normal));
        var hard = Button(setupCard,"Hard · split technical records",38,-288,544,50,() => Select(GameDifficulty.Hard));
        setupChoices = new [] { easy, normal, hard };
        var start = Button(setupCard,"START MISSION",38,-377,544,56,() => mission.Begin(choice));
        PopupPresentation.StyleSetup(setupCard, setupHeading, setupChoices, start);
        Select(choice);

        Pause = PopupPresentation.BuildPause(canvas, settings, mission.OpenModal, mission.CloseModal,
            mission.ReturnToMenu, mission.Restart);

        documentLayout = BuildDocument(canvas, "Technical document", mission.CloseModal, mission.ReturnToMenu);
        Document = documentLayout.gameObject;

        var panel = Modal(canvas,"Industrial Power Distribution Panel",1020,700,out var card);
        Panel = panel.gameObject;
        PopupPresentation.Dress(card);
        Label(card,"KHARVOSS MINING / GRID 02",24,-12,970,25,16,PopupPresentation.Ash,TextAlignmentOptions.Center);
        PopupPresentation.Title(Label(card,"Industrial power distribution panel",24,-39,980,53,28,Ice));
        Bar(card,"Reading separator",24,-101,972,2,Steel);
        status = Label(card,"",24,-110,970,39,23,Cyan);
        mode = Label(card,"",24,-154,475,35,19,Ice);
        spare = Label(card,"",522,-154,472,35,19,Muted,TextAlignmentOptions.Right);
        socketSpace = Frame(card,"Patch bay",topLeft,topLeft,new Vector2(24,-202),new Vector2(972,305),PopupPresentation.ContentBackground);
        var curve = Rect(socketSpace,"Cable rendering",half,half,zero,new Vector2(972,305));
        wires = curve.gameObject.AddComponent<IronDepthWireGraphic>();
        wires.raycastTarget = false;
        Button(card,"MAIN BREAKER",24,-522,188,52,mission.ToggleBreaker);
        Button(card,"CONTINUITY / ROUTING",220,-522,240,52,mission.ToggleMode);
        Button(card,"REPLACE CABLE",468,-522,172,52,mission.ReplaceCable);
        Button(card,"TEST CIRCUIT",648,-522,167,52,mission.TestCircuit);
        Button(card,"RESET",823,-522,173,52,mission.ResetWiring);
        wireHint = Button(card,"HINT",24,-592,120,51,() =>
        {
            if (SettingsRuntime.Hints) GameLanguage.SetText(hint, mission.Hint());
        });
        hint = Label(card,"Drag from left to right. Click a destination to unplug.",154,-589,680,58,18,Muted);
        Button(card,"CLOSE",861,-592,135,51,mission.CloseModal);
        PopupPresentation.BoundLabels(card);
    }

    private readonly Button[] setupChoices;
    private void Select(GameDifficulty value)
    {
        choice = value;
        for (int i = 0; i < setupChoices.Length; i++)
            setupChoices[i].image.color = i == (int)choice ? PopupPresentation.SetupSelectedColor : PopupPresentation.SetupButtonColor;
    }

    public void Show(GameObject modal)
    {
        if (ActiveModal != null) ActiveModal.SetActive(false);
        CancelDrag();
        ActiveModal = modal;
        if (modal != null) modal.SetActive(true);
        if (modal == Panel)
        {
            wireHint.interactable = SettingsRuntime.Hints;
            if (!wireHint.interactable)
                GameLanguage.SetText(hint, "Drag from left to right. Click a destination to unplug.");
            DrawWires();
        }
        SetPrompt("");
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void BuildCircuit(int count)
    {
        if (sources.Count != 0) return;
        for (int i = 0; i < count; i++)
        {
            int index = i;
            float y = -10 - i * (count == 4 ? 72 : 48);
            var source = Button(socketSpace,"",12,y,262,43,() => mission.ClickSource(index));
            var destination = Button(socketSpace,"",699,y,261,43,() => mission.Disconnect(index));
            source.name = "Source " + mission.Circuit.SourceName(i);
            destination.name = "Destination P" + (i + 1);
            sources.Add(source.GetComponentInChildren<TMP_Text>(true));
            destinations.Add(destination.GetComponentInChildren<TMP_Text>(true));
            PopupPresentation.BoundLabels(source.transform);
            PopupPresentation.BoundLabels(destination.transform);
            sourceEnds.Add(SocketPosition((RectTransform)source.transform, true));
            destinationEnds.Add(SocketPosition((RectTransform)destination.transform, false));

            var sourceEvents = source.gameObject.AddComponent<EventTrigger>();
            Hook(sourceEvents, EventTriggerType.PointerDown, e => BeginCable(index, e));
            Hook(sourceEvents, EventTriggerType.BeginDrag, e =>
            {
                if (!MatchesDrag(index, e)) return;
                passedDragThreshold = true;
                UpdateDrag(e);
            });
            Hook(sourceEvents, EventTriggerType.Drag, e =>
            {
                if (MatchesDrag(index, e)) UpdateDrag(e);
            });
            Hook(sourceEvents, EventTriggerType.PointerUp, e =>
            {
                if (MatchesDrag(index, e) && !passedDragThreshold) CancelDrag();
            });
            Hook(sourceEvents, EventTriggerType.EndDrag, e =>
            {
                if (MatchesDrag(index, e)) CancelDrag();
            });

            var destinationEvents = destination.gameObject.AddComponent<EventTrigger>();
            Hook(destinationEvents, EventTriggerType.Drop, e =>
            {
                if (dragging < 0 || e.pointerId != dragPointer || !passedDragThreshold) return;
                int sourceIndex = dragging;
                CancelDrag();
                mission.Connect(sourceIndex, index);
            });
        }

        wires.rectTransform.SetAsLastSibling();
        DisplayCircuit(mission.Circuit, false, mission.SelectedCable, mission.Spares);
    }

    private static void Hook(EventTrigger trigger, EventTriggerType type, Action<PointerEventData> action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(e => action((PointerEventData)e));
        trigger.triggers.Add(entry);
    }

    private Vector2 SocketPosition(RectTransform terminal, bool source)
    {
        Rect bounds = terminal.rect;
        var edge = new Vector3(source ? bounds.xMax : bounds.xMin, bounds.center.y);
        return wires.rectTransform.InverseTransformPoint(terminal.TransformPoint(edge));
    }

    private void BeginCable(int index, PointerEventData e)
    {
        if (!routingEnabled || dragging >= 0 || e.button != PointerEventData.InputButton.Left) return;
        dragging = index;
        dragPointer = e.pointerId;
        passedDragThreshold = false;
        dragPosition = sourceEnds[index];
        UpdateDrag(e);
    }

    private bool MatchesDrag(int index, PointerEventData e) =>
        dragging == index && dragPointer == e.pointerId;

    private void UpdateDrag(PointerEventData e)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                wires.rectTransform, e.position, e.pressEventCamera, out Vector2 point)) return;
        dragPosition = point;
        DrawWires();
    }

    private void CancelDrag()
    {
        if (dragging < 0) return;
        dragging = -1;
        passedDragThreshold = false;
        DrawWires();
    }

    public void DisplayCircuit(IronDepthCircuit state, bool probe, string selected, int spares)
    {
        routingEnabled = !probe && !state.BreakerOn;
        if (!routingEnabled && dragging >= 0) CancelDrag();
        GameLanguage.SetText(status, state.Status);
        status.color = state.Powered ? new Color32(145,237,168,255) : Cyan;
        GameLanguage.SetText(mode, (probe ? "CONTINUITY · " : "ROUTING · ") + (state.BreakerOn ? "BREAKER ON" : "BREAKER OFF"));
        GameLanguage.SetText(spare, "Cable " + selected + "     Spare leads " + spares);
        for (int i = 0; i < sources.Count; i++)
        {
            GameLanguage.SetText(sources[i], state.SourceName(i) + "    " + (state.WasInspected(i) ? state.HasFault(i) ? "OPEN CIRCUIT" : "PASS" : "UNTESTED"));
            sources[i].color = state.WasInspected(i) && state.HasFault(i) ? Amber : Ice;
            GameLanguage.SetText(destinations[i], "P" + (i+1) + (mission.Difficulty == GameDifficulty.Easy ? "    " + state.RequiredSignal(i) : ""));
        }
        DrawWires();
    }

    private void DrawWires()
    {
        wires.Cables.Clear();
        for (int i = 0; i < sourceEnds.Count; i++)
        {
            int end = mission.Circuit.Connection(i);
            if (end >= 0) wires.Cables.Add(new IronDepthWireGraphic.Cable(sourceEnds[i], destinationEnds[end], WireColors[i]));
        }
        if (dragging >= 0) wires.Cables.Add(new IronDepthWireGraphic.Cable(sourceEnds[dragging],dragPosition,WireColors[dragging]));
        wires.SetVerticesDirty();
    }

    public void SetStatus(string value) => GameLanguage.SetText(status, value);
    public void SetPrompt(string value) { GameLanguage.SetText(prompt, value); prompt.transform.parent.gameObject.SetActive(value.Length!=0); }
    public void SetDocument(string title, string body)
    {
        documentLayout.SetContent(title, body);
    }
    public void Notify(string value) { GameLanguage.SetText(notice, value); notice.transform.parent.gameObject.SetActive(true); }
    public void SetTools(bool meter,int count,bool power) => GameLanguage.SetText(tools, (meter ? "Meter ready" : "Meter missing") + "   /   Spare " + count + (power ? "   /   ONLINE" : ""));
    public void SetObjectives(string[] steps, int current)
    {
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < steps.Length; i++)
            text.AppendLine((i < current ? "<color=#8BDDAD>[x]" : i == current ? "<color=#FFC478>[>]" : "<color=#8399A6>[ ]") + "</color>  " + steps[i]);
        GameLanguage.SetText(objectives, text.ToString());
    }

    public void ApplyHudSettings()
    {
        float opacity = SettingsRuntime.HudOpacity;
        if (hudOpacity.alpha != opacity) hudOpacity.alpha = opacity;
        if (crosshair.activeSelf != SettingsRuntime.Crosshair) crosshair.SetActive(SettingsRuntime.Crosshair);
        if (questFrame.gameObject.activeSelf != SettingsRuntime.Objectives)
            questFrame.gameObject.SetActive(SettingsRuntime.Objectives);
    }

    public void Track(Vector3 player,float heading,Vector3 start,Vector3 end,Vector3 objective)
    {
        Place(mapPlayer,player,start,end);
        mapPlayer.localRotation=Quaternion.Euler(0,0,90f-heading);
        Place(mapStart,start,start,end);
        Place(mapEnd,end,start,end);
        Place(mapObjective,objective,start,end);
    }

    private static void Place(RectTransform pin, Vector3 p, Vector3 start, Vector3 end)
    {
        float t = Mathf.InverseLerp(start.z,end.z,p.z);
        pin.anchoredPosition = new Vector2(-87 + t * 174, -1 + Mathf.Clamp(p.x,-9,9) * 4.0f);
    }

    private static RectTransform Dot(Transform parent,string name,Color color,float size=8)
    {
        var t=Frame(parent,name,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,new Vector2(size,size),color);
        if(name=="Player"){t.GetComponent<Image>().enabled=false;Label(t,"▲",0,0,size,size,size,color,TextAlignmentOptions.Center);}
        return t;
    }

    internal static IronDepthDocumentLayout BuildDocument(Transform canvas, string name, Action closeAction, Action mainMenu = null)
    {
        Vector2 topLeft = Vector2.up, topRight = Vector2.one, zero = Vector2.zero;
        var doc = Modal(canvas, name, 720, 252, out var docCard);
        PopupPresentation.Dress(docCard);

        var docTitle = Label(docCard, "", 28, -22, 664, 44, 28, Ice, TextAlignmentOptions.TopLeft);
        docTitle.name = "Document title";
        PopupPresentation.Title(docTitle);

        var readArea = Frame(docCard, "Reading area", topLeft, topLeft, new Vector2(28, -80), new Vector2(664, 80), PopupPresentation.ContentBackground);
        readArea.GetComponent<Image>().raycastTarget = true;
        var viewport = Rect(readArea, "Viewport", zero, zero, zero, zero);
        viewport.anchorMax = Vector2.one;
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect(viewport, "Content", topLeft, topLeft, zero, zero);
        content.anchorMax = topRight;
        var docBody = Label(content, "", 0, 0, 1, 1, 18, Ice, TextAlignmentOptions.TopLeft);
        docBody.name = "Document body";
        PopupPresentation.Copy(docBody);
        var bodyRect = docBody.rectTransform;
        bodyRect.anchorMin = zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = bodyRect.offsetMax = zero;

        var track = Frame(docCard, "Scroll track", topRight, topRight, new Vector2(-14, -80), new Vector2(6, 80), Steel);
        var trackImage = track.GetComponent<Image>();
        trackImage.raycastTarget = true;
        var grip = Frame(track, "Grip", zero, zero, zero, zero, Muted);
        grip.anchorMax = topRight;
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = grip;
        scrollbar.targetGraphic = grip.GetComponent<Image>();
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };

        var scroll = readArea.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = false;
        scroll.scrollSensitivity = 36f;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        var footer = Rect(docCard, "Document footer", zero, zero, new Vector2(28, 0), new Vector2(-56, 78));
        footer.anchorMax = Vector2.right;
        var rule = Frame(footer, "Footer rule", topLeft, topLeft, zero, new Vector2(0, 1), Steel);
        rule.anchorMax = topRight;
        if (mainMenu != null) Button(footer, "MAIN MENU", 0, -12, 172, 44, mainMenu);
        var close = Button(footer, "CLOSE", 0, -12, 156, 44, closeAction);
        PopupPresentation.BoundLabels(footer);
        var closeRect = (RectTransform)close.transform;
        Vector2 closeAnchor = mainMenu == null ? new Vector2(.5f, 1) : topRight;
        closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = closeAnchor;
        closeRect.anchoredPosition = new Vector2(0, -12);

        var documentLayout = doc.gameObject.AddComponent<IronDepthDocumentLayout>();
        documentLayout.Configure(docCard, docTitle, docBody, scroll, track);
        return documentLayout;
    }

    internal static RectTransform Modal(Transform parent,string name,int width,int height,out RectTransform card)
    {
        var shade=Frame(parent,name,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero,new Color32(2,8,14,220));
        shade.anchorMax=Vector2.one;
        shade.GetComponent<Image>().raycastTarget=true;
        card=Frame(shade,"Faceplate",Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,new Vector2(width,height));
        PopupPresentation.Widen(card);
        Bar(card,"Signal rail",0,0,118,4,Amber);
        shade.gameObject.SetActive(false);
        return shade;
    }

    internal static RectTransform Rect(Transform parent,string name,Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 size)
    {
        var obj=new GameObject(name,typeof(RectTransform));
        obj.layer=parent.gameObject.layer;
        var t=(RectTransform)obj.transform;
        t.SetParent(parent,false);
        t.anchorMin=t.anchorMax=anchor;
        t.pivot=pivot;
        t.anchoredPosition=position;
        t.sizeDelta=size;
        return t;
    }

    internal static RectTransform Frame(Transform parent,string name,Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 size,Color? color=null)
    {
        var r=Rect(parent,name,anchor,pivot,position,size);
        var img=r.gameObject.AddComponent<Image>();
        img.color=color??Plate;
        img.raycastTarget=false;
        return r;
    }

    private static void Bar(Transform p,string name,float x,float y,float w,float h,Color color)
        => Frame(p,name,new Vector2(0,1),new Vector2(0,1),new Vector2(x,y),new Vector2(w,h),color);

    internal static TMP_Text Label(Transform p,string value,float x,float y,float w,float h,float font,Color c,TextAlignmentOptions align=TextAlignmentOptions.Left)
    {
        var r=Rect(p,"Text",new Vector2(0,1),new Vector2(0,1),new Vector2(x,y),new Vector2(w,h));
        var l=r.gameObject.AddComponent<TextMeshProUGUI>();
        l.font=TMP_Settings.defaultFontAsset;
        GameLanguage.SetText(l, value);
        l.fontSize=font;
        l.color=c;
        l.alignment=align;
        l.raycastTarget=false;
        return l;
    }

    internal static Button Button(Transform p,string value,float x,float y,float w,float h,Action action)
    {
        var r=Frame(p,value,new Vector2(0,1),new Vector2(0,1),new Vector2(x,y),new Vector2(w,h),Steel);
        var img=r.GetComponent<Image>();img.raycastTarget=true;
        var b=r.gameObject.AddComponent<Button>();
        b.targetGraphic=img;
        b.navigation=new Navigation { mode=Navigation.Mode.None };
        var colors=b.colors;colors.highlightedColor=new Color32(170,225,226,255);colors.pressedColor=new Color32(129,191,194,255);colors.fadeDuration=.09f;b.colors=colors;
        b.onClick.AddListener(()=>action());
        Label(r,value,5,0,w-10,h,18,Ice,TextAlignmentOptions.Center);
        return b;
    }
}

public sealed class IronDepthDocumentLayout : MonoBehaviour
{
    private const float Padding = 28f;
    private const float TitleTop = 22f;
    private const float FooterHeight = 78f;
    private const float FooterGap = 12f;
    private RectTransform card, track;
    private TMP_Text title, body;
    private ScrollRect scroll;

    public void Configure(RectTransform faceplate, TMP_Text heading, TMP_Text copy, ScrollRect reader, RectTransform rail)
    {
        card = faceplate;
        title = heading;
        body = copy;
        scroll = reader;
        track = rail;
    }

    private void OnEnable()
    {
        GameLanguage.Changed += RefreshLocale;
        Refresh(true);
    }

    private void OnDisable() => GameLanguage.Changed -= RefreshLocale;

    private void OnRectTransformDimensionsChange() => Refresh(false);

    private void RefreshLocale() => Refresh(false);

    internal void SetContent(string titleText, string bodyText)
    {
        GameLanguage.SetText(title, titleText);
        GameLanguage.SetText(body, bodyText);
        Refresh(true);
    }

    public void Refresh(bool resetScroll)
    {
        if (card == null || !isActiveAndEnabled) return;

        Rect screen = ((RectTransform)transform).rect;
        float width = Mathf.Clamp(screen.width - 64f, 280f, 720f);
        float maxHeight = Mathf.Clamp(screen.height * .75f, 200f, 750f);
        float textWidth = width - 2f * Padding;
        float titleHeight = Mathf.Ceil(title.GetPreferredValues(title.text, textWidth, Mathf.Infinity).y) + 4f;
        float contentTop = TitleTop + titleHeight + 16f;
        float contentHeight = Mathf.Max(30f, Mathf.Ceil(body.GetPreferredValues(body.text, textWidth, Mathf.Infinity).y) + 6f);
        float chrome = contentTop + FooterHeight + FooterGap;
        float viewHeight = Mathf.Min(Mathf.Max(contentHeight, 250f - chrome), Mathf.Max(1f, maxHeight - chrome));
        card.sizeDelta = new Vector2(width, contentTop + viewHeight + FooterHeight + FooterGap);
        title.rectTransform.sizeDelta = new Vector2(textWidth, titleHeight);

        var area = (RectTransform)scroll.transform;
        area.anchoredPosition = new Vector2(Padding, -contentTop);
        area.sizeDelta = new Vector2(textWidth, viewHeight);
        track.anchoredPosition = new Vector2(-14f, -contentTop);
        track.sizeDelta = new Vector2(6f, viewHeight);
        scroll.content.sizeDelta = new Vector2(0, contentHeight);
        scroll.StopMovement();
        if (resetScroll || contentHeight <= viewHeight)
            scroll.content.anchoredPosition = Vector2.zero;
        else
            scroll.content.anchoredPosition = new Vector2(0,
                Mathf.Clamp(scroll.content.anchoredPosition.y, 0, contentHeight - viewHeight));
    }
}

[RequireComponent(typeof(CanvasRenderer))]
public sealed class IronDepthWireGraphic : MaskableGraphic
{
    public readonly struct Cable
    {
        public readonly Vector2 From, To;
        public readonly Color Color;
        public Cable(Vector2 from,Vector2 to,Color color) { From=from;To=to;Color=color; }
    }
    public readonly List<Cable> Cables=new List<Cable>();

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        foreach (var cable in Cables)
        {
            Vector2 span = cable.To - cable.From;
            float length = span.magnitude;
            if (length < 0.1f) continue;

            float reach = Mathf.Min(125f, length * 0.35f);
            float sag = Mathf.Min(48f, length * 0.16f);
            Vector2 firstControl = cable.From + new Vector2(reach, -sag);
            Vector2 secondControl = cable.To + new Vector2(-reach, -sag);
            DrawStroke(mesh, cable, firstControl, secondControl, 5f, new Color32(5, 11, 15, 255));
            DrawStroke(mesh, cable, firstControl, secondControl, 3.2f, cable.Color);
        }
    }

    private static void DrawStroke(VertexHelper mesh, Cable cable, Vector2 a, Vector2 b, float radius, Color color)
    {
        const int segments = 24;
        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            float u = 1f - t;
            Vector2 point = u * u * u * cable.From + 3f * u * u * t * a +
                            3f * u * t * t * b + t * t * t * cable.To;
            Vector2 tangent = u * u * (a - cable.From) + 2f * u * t * (b - a) + t * t * (cable.To - b);
            if (tangent.sqrMagnitude < 0.0001f) tangent = cable.To - cable.From;
            Vector2 normal = Vector2.Perpendicular(tangent.normalized) * radius;

            int index = mesh.currentVertCount;
            mesh.AddVert(point + normal, color, Vector2.zero);
            mesh.AddVert(point - normal, color, Vector2.zero);
            if (i == 0) continue;
            mesh.AddTriangle(index - 2, index - 1, index + 1);
            mesh.AddTriangle(index - 2, index + 1, index);
        }
    }
}

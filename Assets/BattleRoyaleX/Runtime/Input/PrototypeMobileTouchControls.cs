using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BattleRoyaleX
{
    [DisallowMultipleComponent]
    public sealed partial class PrototypeMobileTouchControls : MonoBehaviour
    {
        public bool runInEditor;
        public CharacterRuntime Player => player;
        sealed class AbilityButtonView
        {
            public AbilitySlot slot;
            public RectTransform rect;
            public Image cooldown;
            public Text label;
            public Text charge;
            public Image face;
            public Color defaultColor;
        }

        sealed class ItemButtonView
        {
            public int slot;
            public RectTransform rect;
            public Image progress;
            public Text label;
        }

        const float JoystickRadius = 88f;
        const float JoystickDeadZone = 0.10f;
        const float AimThreshold = 18f;

        readonly Dictionary<AbilitySlot, AbilityButtonView> abilityButtons = new Dictionary<AbilitySlot, AbilityButtonView>();
        readonly List<ItemButtonView> itemButtons = new List<ItemButtonView>();
        CharacterRuntime player;
        Font font;
        RectTransform safeRoot;
        RectTransform joystickBase;
        RectTransform joystickKnob;
        RectTransform aimLine;
        RectTransform cancelZone;
        RectTransform pickupButton;
        Text pickupLabel;
        WorldPickup nearbyPickup;
        float nextPickupScanAt;
        Camera worldCamera;
        Sprite circleSprite;
        Rect lastSafeArea;

        Vector2 joystickOrigin;
        Vector2 joystickScreenDirection;
        Vector3 joystickWorldDirection;
        float joystickMagnitude;
        int joystickPointer = int.MinValue;

        int aimPointer = int.MinValue;
        AbilitySlot aimSlot;
        Vector2 aimStart;
        Vector2 aimCurrent;
        int basicPointer = int.MinValue;
        Vector2 basicStart, basicCurrent;
        AbilityDefinition aimingAbility;
        AbilityDefinition heldBasicAbility;
        int touchResetVersion;
        MobileAbilityAimPreview worldAim;
        Text castFeedback;
        float feedbackUntil;
        bool bufferedCast;
        AbilitySlot bufferedSlot;
        Vector3 bufferedDirection, bufferedPoint;
        bool bufferedManual;
        float bufferUntil;

        void Start()
        {
            if (!Application.isMobilePlatform && !runInEditor)
            {
                enabled = false;
                return;
            }

            player = FindObjectsByType<CharacterRuntime>().FirstOrDefault(c => c.TeamId == TeamId.PlayerTwo);
            if (player == null) return;
            PrototypeLocalInput keyboard = player.GetComponent<PrototypeLocalInput>();
            if (keyboard != null) keyboard.enabled = false;
            worldCamera = Camera.main;
            EnsureEventSystem();
            Build();
            SelectPlayer(player);
        }

        void Update()
        {
            if (player == null || player.Motor == null) return;
            if (player.Health.IsDead || menuOpen || editingLayout || Time.timeScale <= 0f)
                ClearTouches();
            if ((aimPointer != int.MinValue || basicPointer != int.MinValue) && player.Abilities.ResetVersion != touchResetVersion)
                ClearTouches();
            if (basicPointer != int.MinValue && player.Abilities.GetEquipped(AbilitySlot.BasicAttack) != heldBasicAbility)
            { basicPointer = int.MinValue; player.Abilities.ReleaseBasicAttackInput(); }
            if (aimPointer != int.MinValue && player.Abilities.GetAimDefinition(aimSlot) != aimingAbility)
                CancelAimVisuals();
            UpdateSafeArea();
            RefreshJoystickTouch();
            SyncMovement();
            if (castFeedback != null && Time.unscaledTime > feedbackUntil) castFeedback.text = "";
            if (aimPointer != int.MinValue) UpdateWorldAim();
            if (basicPointer != int.MinValue && aimPointer == int.MinValue) RepeatBasicAttack();
            if (bufferedCast)
            {
                if (Time.time > bufferUntil) { bufferedCast = false; ShowCastFeedback("AGUARDE A HABILIDADE ATUAL"); }
                else if (!player.Abilities.IsActionBusy && !player.Motor.IsDashing)
                { bufferedCast = false; SubmitCast(bufferedSlot, bufferedDirection, bufferedPoint, bufferedManual, false); }
            }

            UpdateAbilityButtons();
            UpdateLabControls();
            UpdateItemButtons();
            UpdatePickupButton();
            if (menuOpen) RefreshSkillInfo();
        }

        void OnDisable() { ClearTouches(); RestoreTimeScale(); }
        void OnApplicationFocus(bool focused) { if (!focused) ClearTouches(); }
        void OnApplicationPause(bool paused) { if (paused) ClearTouches(); }

        void ClearTouches()
        {
            bufferedCast = false;
            if (player != null && player.Abilities != null) player.Abilities.ReleaseBasicAttackInput();
            basicPointer = int.MinValue;
            aimingAbility = null;
            heldBasicAbility = null;
            if (worldAim != null) worldAim.gameObject.SetActive(false);
            joystickPointer = aimPointer = int.MinValue;
            joystickScreenDirection = Vector2.zero;
            joystickWorldDirection = Vector3.zero;
            joystickMagnitude = 0f;
            if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;
            if (joystickBase != null) joystickBase.gameObject.SetActive(false);
            if (aimLine != null) aimLine.gameObject.SetActive(false);
            if (cancelZone != null) cancelZone.gameObject.SetActive(false);
            if (player != null && player.Motor != null) player.Motor.StopMovementImmediately();
        }

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(transform, false);
        }

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 20);
            circleSprite = BuildCircleSprite(128);

            GameObject canvasObject = new GameObject("MobileTouchControls_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            safeRoot = CreateRect(canvasObject.GetComponent<RectTransform>(), "SafeAreaRoot");
            safeRoot.pivot = Vector2.zero;
            lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
            UpdateSafeArea();
            CreateMovementRegion();
            CreateJoystickVisuals();
            CreateAimVisuals();

            CreateAbilityButton("Attack", AbilitySlot.BasicAttack, new Vector2(-210f, 210f), 328f, "ATAQUE", new Color(0.90f, 0.18f, 0.09f, 0.92f));
            CreateAbilityButton("Defense", AbilitySlot.Defense, new Vector2(-555f, 205f), 232f, "ESQUIVA", new Color(0.10f, 0.48f, 0.95f, 0.92f));
            CreateAbilityButton("Movement", AbilitySlot.Movement, new Vector2(-515f, 485f), 232f, "DASH", new Color(0.62f, 0.18f, 0.98f, 0.92f));
            CreateAbilityButton("Ultimate", AbilitySlot.Ultimate, new Vector2(-235f, 615f), 260f, "ULT", new Color(1f, 0.62f, 0.04f, 0.96f));

            for (int slot = 0; slot < 4; slot++)
                CreateItemButton(slot, new Vector2(-350f + slot * 180f, 100f));

            CreatePickupButton();
            BuildSettings();
            RectTransform feedbackRoot = CreateRect(safeRoot, "CastFeedback");
            feedbackRoot.anchorMin = feedbackRoot.anchorMax = new Vector2(0.5f, 0f);
            feedbackRoot.anchoredPosition = new Vector2(0f, 280f);
            feedbackRoot.sizeDelta = new Vector2(780f, 55f);
            castFeedback = AddLabel(feedbackRoot, "", 28);
            castFeedback.resizeTextForBestFit = true;
            castFeedback.resizeTextMaxSize = 28;
            GameObject preview = new GameObject("WorldAbilityAim");
            preview.transform.SetParent(transform);
            worldAim = preview.AddComponent<MobileAbilityAimPreview>();
            preview.SetActive(false);
        }

        void CreateMovementRegion()
        {
            GameObject region = new GameObject("MovementTouchRegion", typeof(RectTransform), typeof(Image), typeof(EventTrigger));
            region.transform.SetParent(safeRoot, false);
            RectTransform rect = region.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0.48f, 0.82f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            region.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
            EventTrigger trigger = region.GetComponent<EventTrigger>();
            trigger.triggers = new List<EventTrigger.Entry>();
            AddTrigger(trigger, EventTriggerType.PointerDown, BeginJoystick);
            AddTrigger(trigger, EventTriggerType.Drag, DragJoystick);
            AddTrigger(trigger, EventTriggerType.PointerUp, EndJoystick);
            AddTrigger(trigger, EventTriggerType.Cancel, EndJoystick);
        }

        void CreateJoystickVisuals()
        {
            joystickBase = CreateCircle(safeRoot, "Analogico", Vector2.zero, 224f, new Color(0.04f, 0.10f, 0.20f, 0.58f), false);
            joystickKnob = CreateCircle(joystickBase, "Analogico_Knob", Vector2.zero, 84f, new Color(0.22f, 0.75f, 1f, 0.88f), false);
            joystickKnob.anchorMin = joystickKnob.anchorMax = joystickKnob.pivot = new Vector2(0.5f, 0.5f);
            joystickBase.gameObject.SetActive(false);
        }

        void CreateAimVisuals()
        {
            GameObject lineObject = new GameObject("AimLine", typeof(RectTransform), typeof(Image));
            lineObject.transform.SetParent(safeRoot, false);
            aimLine = lineObject.GetComponent<RectTransform>();
            aimLine.anchorMin = aimLine.anchorMax = aimLine.pivot = Vector2.zero;
            aimLine.sizeDelta = new Vector2(160f, 12f);
            lineObject.GetComponent<Image>().color = new Color(0.62f, 0.38f, 1f, 0.72f);
            lineObject.GetComponent<Image>().raycastTarget = false;
            lineObject.SetActive(false);

            cancelZone = CreateCircle(safeRoot, "CancelAim", new Vector2(-550f, 765f), 184f, new Color(0.35f, 0.06f, 0.10f, 0.82f), false);
            cancelZone.anchorMin = cancelZone.anchorMax = new Vector2(1f, 0f);
            cancelZone.pivot = Vector2.one * 0.5f;
            AddLabel(cancelZone, "×", 48);
            cancelZone.gameObject.SetActive(false);
        }

        void CreateAbilityButton(string name, AbilitySlot slot, Vector2 position, float diameter, string label, Color color)
        {
            RectTransform rect = CreateCircle(safeRoot, name, position, diameter, color, true);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = Vector2.one * 0.5f;
            Text labelText = AddLabel(rect, label, slot == AbilitySlot.BasicAttack ? 38 : 28);

            RectTransform cooldownRect = CreateCircle(rect, "Cooldown", Vector2.zero, diameter - 8f, new Color(0.02f, 0.03f, 0.06f, 0.72f), false);
            cooldownRect.anchorMin = cooldownRect.anchorMax = cooldownRect.pivot = new Vector2(0.5f, 0.5f);
            Image cooldown = cooldownRect.GetComponent<Image>();
            cooldown.type = Image.Type.Filled;
            cooldown.fillMethod = Image.FillMethod.Radial360;
            cooldown.fillOrigin = 2;
            cooldown.fillClockwise = false;
            cooldown.raycastTarget = false;
            cooldownRect.SetAsFirstSibling();

            Text charge = AddLabel(rect, "", 28);
            charge.alignment = TextAnchor.UpperRight;
            charge.rectTransform.offsetMin = new Vector2(0f, diameter * 0.45f);
            charge.rectTransform.offsetMax = new Vector2(-8f, -5f);

            EventTrigger trigger = rect.gameObject.AddComponent<EventTrigger>();
            trigger.triggers = new List<EventTrigger.Entry>();
            AddTrigger(trigger, EventTriggerType.PointerDown, data => BeginAim(slot, data as PointerEventData));
            AddTrigger(trigger, EventTriggerType.Drag, DragAim);
            AddTrigger(trigger, EventTriggerType.PointerUp, EndAim);
            AddTrigger(trigger, EventTriggerType.Cancel, CancelAim);
            abilityButtons[slot] = new AbilityButtonView { slot = slot, rect = rect, cooldown = cooldown, label = labelText, charge = charge, face = rect.GetComponent<Image>(), defaultColor = color };
        }

        void CreateItemButton(int slot, Vector2 position)
        {
            RectTransform rect = CreateCircle(safeRoot, "Item_" + (slot + 1), position, 164f, new Color(0.12f, 0.27f, 0.20f, 0.86f), true);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = Vector2.one * 0.5f;
            Text label = AddLabel(rect, (slot + 1).ToString(), 25);
            RectTransform progressRect = CreateCircle(rect, "UseProgress", Vector2.zero, 152f, new Color(0.12f, 1f, 0.50f, 0.64f), false);
            progressRect.anchorMin = progressRect.anchorMax = progressRect.pivot = new Vector2(0.5f, 0.5f);
            Image progress = progressRect.GetComponent<Image>();
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Radial360;
            progress.fillOrigin = 2;
            progress.fillAmount = 0f;
            progress.raycastTarget = false;
            progressRect.SetAsFirstSibling();
            EventTrigger trigger = rect.gameObject.AddComponent<EventTrigger>();
            trigger.triggers = new List<EventTrigger.Entry>();
            AddTrigger(trigger, EventTriggerType.PointerDown, data =>
            {
                if (!player || !player.Inventory || slot >= player.Inventory.Slots.Count) return;
                var selected = player.Inventory.Slots[slot];
                if (player.Inventory.UseSlot(slot) && selected.element != Element.None && !player.Inventory.IsUsingItem)
                    ShowCastFeedback("EQUIPADO · " + selected.displayName + " · " + player.Elements.Summary);
            });
            itemButtons.Add(new ItemButtonView { slot = slot, rect = rect, progress = progress, label = label });
        }

        void CreatePickupButton()
        {
            pickupButton = CreateCircle(safeRoot, "Pickup", new Vector2(790f, 365f), 252f,
                new Color(0.10f, 0.72f, 0.42f, 0.94f), true);
            pickupButton.anchorMin = pickupButton.anchorMax = Vector2.zero;
            pickupButton.pivot = Vector2.one * 0.5f;
            pickupLabel = AddLabel(pickupButton, "PEGAR", 28);
            EventTrigger trigger = pickupButton.gameObject.AddComponent<EventTrigger>();
            trigger.triggers = new List<EventTrigger.Entry>();
            AddTrigger(trigger, EventTriggerType.PointerDown, data =>
            {
                if (!nearbyPickup || !player || editingLayout || menuOpen ||
                    (player.transform.position - nearbyPickup.transform.position).sqrMagnitude > 2.6f * 2.6f) return;
                bool direct = !nearbyPickup.CanCollect(player);
                if (!nearbyPickup.TryCollect(player, direct)) return;
                if (direct) ShowCastFeedback("EQUIPADO · " + nearbyPickup.item.displayName + " · " + player.Elements.Summary);
                nearbyPickup = null;
            });
            pickupButton.gameObject.SetActive(false);
        }

        void UpdateSafeArea()
        {
            if (safeRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect area = Screen.safeArea;
            if (area == lastSafeArea) return;
            if (lastSafeArea.width > 0f) ClearTouches();
            lastSafeArea = area;
            safeRoot.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safeRoot.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
        }

        void BeginJoystick(BaseEventData data)
        {
            PointerEventData pointer = data as PointerEventData;
            if (pointer == null || joystickPointer != int.MinValue) return;
            if (!ScreenToSafe(pointer.position, out joystickOrigin)) return;
            joystickPointer = pointer.pointerId;
            joystickBase.gameObject.SetActive(true);
            joystickBase.anchorMin = joystickBase.anchorMax = joystickBase.pivot = Vector2.zero;
            joystickBase.anchoredPosition = joystickOrigin;
            UpdateJoystick(pointer.position);
        }

        void DragJoystick(BaseEventData data)
        {
            PointerEventData pointer = data as PointerEventData;
            if (pointer != null && pointer.pointerId == joystickPointer) UpdateJoystick(pointer.position);
        }

        void EndJoystick(BaseEventData data)
        {
            PointerEventData pointer = data as PointerEventData;
            if (pointer == null || pointer.pointerId != joystickPointer) return;
            ClearJoystick();
        }

        void ClearJoystick()
        {
            joystickPointer = int.MinValue;
            joystickScreenDirection = Vector2.zero;
            joystickWorldDirection = Vector3.zero;
            joystickMagnitude = 0f;
            if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;
            if (joystickBase != null) joystickBase.gameObject.SetActive(false);
            if (player != null && player.Motor != null) player.Motor.SetMoveInput(Vector2.zero);
        }

        void RefreshJoystickTouch()
        {
            // UI drag/up delivery is not the source of truth for a physical finger.
            // Read only the movement finger, never the first touch or the skill pointer.
            if (joystickPointer < 0 || !Application.isMobilePlatform) return;
            for (int index = 0; index < Input.touchCount; index++)
            {
                Touch touch = Input.GetTouch(index);
                if (touch.fingerId != joystickPointer) continue;
                ApplyJoystickTouch(touch.fingerId, touch.position, touch.phase);
                return;
            }
            ClearJoystick(); // Lost release/cancel must not leave the last direction latched.
        }

        void ApplyJoystickTouch(int fingerId, Vector2 position, TouchPhase phase)
        {
            if (fingerId != joystickPointer) return;
            if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled) ClearJoystick();
            else UpdateJoystick(position);
        }

        void UpdateJoystick(Vector2 screenPosition)
        {
            if (!ScreenToSafe(screenPosition, out Vector2 local)) return;
            Vector2 delta = local - joystickOrigin;
            if (delta.magnitude > JoystickRadius)
            {
                joystickOrigin = local - delta.normalized * JoystickRadius;
                joystickBase.anchoredPosition = joystickOrigin;
                delta = local - joystickOrigin;
            }
            float raw = Mathf.Clamp01(delta.magnitude / JoystickRadius);
            joystickMagnitude = raw <= JoystickDeadZone ? 0f : Mathf.InverseLerp(JoystickDeadZone, .8f, raw);
            joystickScreenDirection = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector2.zero;
            joystickWorldDirection = ScreenVectorToWorld(joystickScreenDirection);
            SyncMovement();
            joystickKnob.anchoredPosition = Vector2.ClampMagnitude(delta, JoystickRadius);
        }

        void BeginAim(AbilitySlot slot, PointerEventData pointer)
        {
            if (pointer == null || player == null || player.Health.IsDead) return;
            if (slot == AbilitySlot.BasicAttack)
            {
                if (basicPointer != int.MinValue || aimPointer != int.MinValue) return;
                basicPointer = pointer.pointerId;
                touchResetVersion = player.Abilities.ResetVersion;
                heldBasicAbility = player.Abilities.GetEquipped(AbilitySlot.BasicAttack);
                basicStart = basicCurrent = pointer.position;
                RepeatBasicAttack();
                return;
            }
            if (aimPointer != int.MinValue) return;
            // A skill gesture has priority over a held basic attack; never restart it implicitly.
            basicPointer = int.MinValue;
            player.Abilities.ReleaseBasicAttackInput();
            aimPointer = pointer.pointerId;
            aimSlot = slot;
            aimingAbility = player.Abilities.GetAimDefinition(slot);
            touchResetVersion = player.Abilities.ResetVersion;
            aimStart = aimCurrent = pointer.position;
            aimLine.gameObject.SetActive(true);
            cancelZone.gameObject.SetActive(true);
            UpdateAimVisual();
        }

        void DragAim(BaseEventData data)
        {
            PointerEventData pointer = data as PointerEventData;
            if (pointer != null && pointer.pointerId == basicPointer)
            { basicCurrent = pointer.position; return; }
            if (pointer == null || pointer.pointerId != aimPointer) return;
            aimCurrent = pointer.position;
            UpdateAimVisual();
        }

        void EndAim(BaseEventData data)
        {
            PointerEventData pointer = data as PointerEventData;
            if (pointer != null && pointer.pointerId == basicPointer)
            { basicPointer = int.MinValue; player.Abilities.ReleaseBasicAttackInput(); return; }
            if (pointer == null || pointer.pointerId != aimPointer) return;
            aimCurrent = pointer.position;
            bool cancelled = IsOverCancel(pointer.position);
            AbilitySlot slot = aimSlot;
            if (player.Health.IsDead || player.Abilities.ResetVersion != touchResetVersion ||
                player.Abilities.GetAimDefinition(slot) != aimingAbility) cancelled = true;
            Vector2 drag = aimCurrent - aimStart;
            CancelAimVisuals();
            if (cancelled || player == null || player.Abilities == null) return;
            bool manualAim = drag.magnitude >= AimThreshold;
            Vector3 direction = manualAim ? ResolveAimDirection(drag, slot) : Vector3.zero;
            Vector3 point = manualAim ? player.Abilities.PreviewAimPoint(slot, direction, true, AimFraction(drag)) : Vector3.zero;
            SubmitCast(slot, direction, point, manualAim);
        }

        float AimFraction(Vector2 drag) => Mathf.Clamp(drag.magnitude / (150f * Screen.height / 1080f), 0.15f, 1f);

        void SyncMovement()
        {
            if (!menuOpen && !editingLayout && player && !player.Health.IsDead)
                player.Motor.SetMoveInput(new Vector2(joystickWorldDirection.x, joystickWorldDirection.z) * joystickMagnitude);
        }

        void RepeatBasicAttack()
        {
            if (player == null || player.Abilities == null || player.Health.IsDead || IsOverCancel(basicCurrent)) return;
            Vector2 drag = basicCurrent - basicStart;
            if (drag.magnitude >= AimThreshold)
                player.Abilities.TryUse(AbilitySlot.BasicAttack, ResolveAimDirection(drag, AbilitySlot.BasicAttack));
            else player.Abilities.TryUse(AbilitySlot.BasicAttack);
        }

        void ShowCastFeedback(string text)
        { if (castFeedback != null) castFeedback.text = text; feedbackUntil = Time.unscaledTime + 1.2f; }

        void SubmitCast(AbilitySlot slot, Vector3 direction, Vector3 point, bool manual, bool allowBuffer = true)
        {
            bool accepted = manual ? player.Abilities.TryUseAimed(slot, direction, point) : player.Abilities.TryUse(slot);
            if (accepted) { bufferedCast = false; return; }
            AbilityDefinition ability = player.Abilities.GetEquipped(slot);
            if (allowBuffer && player.Abilities.IsActionBusy && slot != AbilitySlot.BasicAttack)
            {
                bufferedCast = true; bufferedSlot = slot; bufferedDirection = direction; bufferedPoint = point;
                bufferedManual = manual; bufferUntil = Time.time + 0.22f; return;
            }
            if (ability != null && player.Energy.CurrentEnergy < ability.energyCost) ShowCastFeedback("ENERGIA INSUFICIENTE");
            else if (player.Abilities.GetCooldownRemaining(slot) > 0f && !player.Abilities.CanRecast(slot))
                ShowCastFeedback("RECARGA: " + player.Abilities.GetCooldownRemaining(slot).ToString("0.0") + " s");
            else ShowCastFeedback("AGUARDE A HABILIDADE ATUAL");
        }

        void UpdateWorldAim()
        {
            if (worldAim == null || player == null || player.Abilities == null) return;
            Vector2 drag = aimCurrent - aimStart;
            Vector3 direction = ResolveAimDirection(drag, aimSlot);
            Vector3 endpoint = player.Abilities.PreviewAimPoint(aimSlot, direction,
                drag.magnitude >= AimThreshold, drag.magnitude >= AimThreshold ? AimFraction(drag) : 1f);
            worldAim.Show(player.transform.position, endpoint, player.Abilities.GetAimDefinition(aimSlot), player, direction);
            if (castFeedback != null && !IsOverCancel(aimCurrent))
            {
                AbilityDefinition selected = player.Abilities.GetAimDefinition(aimSlot);
                castFeedback.text = AbilityAimSolution.IsTracking(selected) || selected != null && selected.seeking
                    ? "TRAJETO PREVISTO · ALVO PODE SE MOVER" :
                    AbilityAimSolution.IsGroundTarget(selected) ? "ARRASTE: DIREÇÃO E DISTÂNCIA · SOLTE: EXECUTAR" : "ARRASTE: DIREÇÃO · SOLTE: EXECUTAR";
                feedbackUntil = Time.unscaledTime + 0.12f;
            }
        }

        void CancelAim(BaseEventData data)
        {
            PointerEventData pointer = data as PointerEventData;
            if (pointer != null && pointer.pointerId == basicPointer)
            { basicPointer = int.MinValue; player.Abilities.ReleaseBasicAttackInput(); }
            if (pointer != null && pointer.pointerId == aimPointer) CancelAimVisuals();
        }

        void CancelAimVisuals()
        {
            if (worldAim != null) worldAim.gameObject.SetActive(false);
            aimPointer = int.MinValue;
            aimingAbility = null;
            aimLine.gameObject.SetActive(false);
            cancelZone.gameObject.SetActive(false);
        }

        void UpdateAimVisual()
        {
            if (!ScreenToSafe(aimStart, out Vector2 start) || !ScreenToSafe(aimCurrent, out Vector2 current)) return;
            Vector2 delta = current - start;
            float length = Mathf.Clamp(delta.magnitude, 40f, 360f);
            aimLine.anchoredPosition = start;
            aimLine.sizeDelta = new Vector2(length, aimSlot == AbilitySlot.Ultimate ? 16f : 11f);
            aimLine.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            aimLine.GetComponent<Image>().color = IsOverCancel(aimCurrent)
                ? new Color(1f, 0.18f, 0.18f, 0.85f)
                : new Color(0.62f, 0.38f, 1f, 0.78f);
        }

        bool IsOverCancel(Vector2 screenPoint)
        {
            return cancelZone != null && RectTransformUtility.RectangleContainsScreenPoint(cancelZone, screenPoint, null);
        }

        Vector3 ResolveAimDirection(Vector2 screenDrag, AbilitySlot slot)
        {
            if (screenDrag.magnitude >= AimThreshold) return ScreenVectorToWorld(screenDrag.normalized);
            var fallback=joystickMagnitude>.001f ? joystickWorldDirection : player.Motor.Facing;
            var skill=player.Abilities.GetAimDefinition(slot);
            return player.Abilities.AssistedDirection(skill,fallback);
        }

        Vector3 ScreenVectorToWorld(Vector2 screenDirection)
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (worldCamera == null) return new Vector3(screenDirection.x, 0f, screenDirection.y).normalized;
            // Project two screen points onto the same ground plane. Normalizing camera axes
            // independently distorts diagonal aim with an oblique orthographic camera.
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Plane ground = new Plane(Vector3.up, player != null ? player.transform.position : Vector3.zero);
            Ray start = worldCamera.ScreenPointToRay(center);
            Ray end = worldCamera.ScreenPointToRay(center + screenDirection * 100f);
            if (!ground.Raycast(start, out float a) || !ground.Raycast(end, out float b))
                return new Vector3(screenDirection.x, 0f, screenDirection.y).normalized;
            Vector3 result = end.GetPoint(b) - start.GetPoint(a);
            result.y = 0f;
            return result.sqrMagnitude > 0.001f ? result.normalized : Vector3.zero;
        }

        void UpdateAbilityButtons()
        {
            if (player == null || player.Abilities == null) return;
            foreach (AbilityButtonView view in abilityButtons.Values)
            {
                AbilityDefinition ability = player.Abilities.GetEquipped(view.slot);
                float remaining = player.Abilities.GetCooldownRemaining(view.slot);
                if (view.slot == AbilitySlot.BasicAttack) remaining = 0f;
                float total = ability != null ? Mathf.Max(0.01f, ability.cooldown) : 1f;
                bool hunt = view.slot == AbilitySlot.Ultimate && player.Abilities.IsHuntRecastReady;
                bool activeCharges = player.Abilities.CanRecast(view.slot);
                view.cooldown.fillAmount = activeCharges ? 0f : Mathf.Clamp01(remaining / total);
                view.charge.text = hunt ? "2ª · " + player.Abilities.HuntTimeRemaining.ToString("0.0") + "s" :
                    activeCharges ? "REATIVAR" :
                    remaining > 0f ? remaining.ToString("0.0") + "s" : "";
                if (ability != null)
                {
                    var element = player.Elements.Rune(view.slot);
                    view.face.color = element == Element.None ? view.defaultColor :
                        Color.Lerp(ElementSet.Tint(element), new Color(.04f, .05f, .12f), .46f);
                    view.label.text = AbilityLabel(ability, view.slot);
                    if (activeCharges && ability.behavior == AbilityBehavior.CloneTeleport)
                        view.label.text += " ×" + player.GetComponent<CloneTeleportController>().Remaining;
                }
            }
        }

        void UpdateItemButtons()
        {
            if (player == null || player.Inventory == null) return;
            foreach (ItemButtonView view in itemButtons)
            {
                ItemDefinition item = view.slot < player.Inventory.Slots.Count ? player.Inventory.Slots[view.slot] : null;
                view.label.resizeTextForBestFit = true;
                view.label.text = item == null ? (view.slot + 1).ToString() : ItemLabel(item);
                view.rect.GetComponent<Image>().color = item == null
                    ? new Color(0.08f, 0.10f, 0.12f, 0.58f)
                    : Color.Lerp(WorldPickup.ColorFor(item), Color.black, 0.35f);
                bool active = player.Inventory.IsUsingItem && player.Inventory.ActiveItem == item;
                view.progress.fillAmount = active ? player.Inventory.ActiveUseProgress : 0f;
            }
        }

        void UpdatePickupButton()
        {
            if (pickupButton == null || player == null) return;
            if (Time.unscaledTime >= nextPickupScanAt)
            {
                nextPickupScanAt = Time.unscaledTime + 0.10f;
                nearbyPickup = WorldPickup.FindNearestCollectible(player, 2.6f, true);
                if (!editingLayout && !menuOpen && nearbyPickup && nearbyPickup.TryAutoCollect(player))
                {
                    nearbyPickup = null;
                    ShowCastFeedback("NA MOCHILA · toque no item para usar");
                }
            }
            bool visible = nearbyPickup && (nearbyPickup.CanCollect(player) || nearbyPickup.CanEquip(player));
            pickupButton.gameObject.SetActive(visible || editingLayout);
            if (visible)
            {
                pickupLabel.text = nearbyPickup.CanCollect(player) ? "PEGAR\n" + ShortName(nearbyPickup.item.displayName, 12) :
                    "EQUIPAR\n" + nearbyPickup.item.displayName;
                pickupButton.GetComponent<Image>().color = Color.Lerp(WorldPickup.ColorFor(nearbyPickup.item), Color.black, 0.18f);
            }
        }

        static string AbilityLabel(AbilityDefinition ability, AbilitySlot slot)
        {
            if (ability == null) return slot.ToString().ToUpperInvariant();
            if (slot == AbilitySlot.BasicAttack) return "ATAQUE";
            if (slot == AbilitySlot.Defense && ability.behavior == AbilityBehavior.Dodge) return "ESQUIVA";
            return ShortName(ability.displayName, 12);
        }

        static string ItemLabel(ItemDefinition item)
        {
            if (item == null) return "";
            if (item.kind == ItemKind.Heal) return "CURA";
            if (item.kind == ItemKind.Energy) return "ENERGIA";
            if (item.kind == ItemKind.CooldownRefresh) return "RECARGA";
            if (item.kind == ItemKind.Tactical && item.tacticalKind == TacticalKind.Smoke) return "FUMAÇA";
            if (item.element != Element.None)
            {
                string kind = item.kind == ItemKind.Weapon ? "ARMA" : item.kind == ItemKind.Armor ? "DEF" :
                    item.variationAbility ? "S" + (int)item.variationAbility.slot + (char)('A'+item.variationAbility.variantIndex) : "RUNA";
                return "EQUIPAR\n" + kind + "\n" + ElementSet.Label(item.element);
            }
            if (item.kind == ItemKind.Variation) return "RUNA\n" + ShortName(item.displayName.Replace("Runa: ", ""), 8);
            return ShortName(item.displayName, 9);
        }

        static string ShortName(string value, int max)
        {
            if (string.IsNullOrWhiteSpace(value)) return "ITEM";
            string clean = value.Replace("Runa: ", "").Trim().ToUpperInvariant();
            if (clean.Length <= max) return clean;
            int space = clean.LastIndexOf(' ', Mathf.Min(max, clean.Length - 1));
            return clean.Substring(0, space > 3 ? space : max);
        }

        bool ScreenToSafe(Vector2 screen, out Vector2 local) => RectTransformUtility.ScreenPointToLocalPointInRectangle(safeRoot, screen, null, out local);

        RectTransform CreateCircle(RectTransform parent, string name, Vector2 position, float diameter, Color color, bool raycast)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = Vector2.one * diameter;
            Image image = go.GetComponent<Image>();
            image.sprite = circleSprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (raycast) go.AddComponent<CircleRaycastFilter>();
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.80f, 0.92f, 1f, 0.76f);
            outline.effectDistance = new Vector2(2f, -2f);
            return rect;
        }

        Text AddLabel(RectTransform parent, string value, int size)
        {
            GameObject go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        static RectTransform CreateRect(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        void AddTrigger(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> callback)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(data => { if (!menuOpen && !editingLayout) callback(data); });
            trigger.triggers.Add(entry);
        }

        static Sprite BuildCircleSprite(int size)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "BRX_RuntimeCircle" };
            Color32[] pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float radius = center - 1f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius - distance + 1f) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, 100f);
        }
    }

    public sealed class CircleRaycastFilter : MonoBehaviour, ICanvasRaycastFilter
    {
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            RectTransform rect = transform as RectTransform;
            if (rect == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, eventCamera, out Vector2 local)) return false;
            Vector2 centered = local - rect.rect.center;
            Vector2 normalized = new Vector2(centered.x / Mathf.Max(1f, rect.rect.width), centered.y / Mathf.Max(1f, rect.rect.height));
            return normalized.sqrMagnitude <= 0.25f;
        }
    }
}

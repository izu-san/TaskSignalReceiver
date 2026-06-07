using System;
using System.Linq;
using System.Reflection;
using Core.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed partial class JobSignalReceiverMod
{
    private static void AddAutoCompleteToggle(HUDSidePanelModuleDropdownSelector dropdown, AutoCompleteDropdownData data)
    {
        HUDToggleControl template = FindToggleTemplate();
        if (template == null)
        {
            return;
        }

        ExtendDropdownModuleForToggle(dropdown);
        MoveDropdownControl(dropdown, 36f);

        GameObject toggleRow = new GameObject("JobSignalReceiverAutoCompleteToggleRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        toggleRow.transform.SetParent(dropdown.transform, false);
        toggleRow.name = "JobSignalReceiverAutoCompleteToggle";
        toggleRow.SetActive(true);

        RectTransform rowTransform = (RectTransform)toggleRow.transform;
        rowTransform.anchorMin = new Vector2(0f, 0f);
        rowTransform.anchorMax = new Vector2(1f, 0f);
        rowTransform.pivot = new Vector2(0.5f, 1f);
        rowTransform.anchoredPosition = new Vector2(0f, 42f);
        rowTransform.sizeDelta = new Vector2(0f, 32f);

        HorizontalLayoutGroup layout = toggleRow.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.spacing = 12f;
        layout.padding = new RectOffset(0, 0, 0, 0);

        LayoutElement rowLayout = toggleRow.GetComponent<LayoutElement>();
        rowLayout.minHeight = 32f;
        rowLayout.preferredHeight = 32f;

        GameObject label = CreateToggleLabel(toggleRow.transform, FindLocalizationResolver(dropdown));
        LayoutElement labelLayout = label.AddComponent<LayoutElement>();
        labelLayout.flexibleWidth = 1f;
        labelLayout.preferredHeight = 28f;

        HUDToggleControl toggle = UnityEngine.Object.Instantiate(template, toggleRow.transform);
        if (toggle == null)
        {
            UnityEngine.Object.Destroy(toggleRow);
            return;
        }

        toggle.gameObject.name = "AutoCompleteToggle";
        LayoutElement toggleLayout = toggle.gameObject.AddComponent<LayoutElement>();
        toggleLayout.minWidth = 74f;
        toggleLayout.preferredWidth = 74f;
        toggleLayout.minHeight = 32f;
        toggleLayout.preferredHeight = 32f;
        toggle.SetValueInstantSilent(data.GetAutoComplete());

        Button button = toggle.GetComponentInChildren<Button>(true);
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(new UnityAction(() =>
            {
                bool nextValue = !toggle.Value;
                toggle.SetValueInstantSilent(nextValue);
                data.SetAutoComplete(nextValue);
            }));
        }
    }

    private static void ExtendDropdownModuleForToggle(HUDSidePanelModuleDropdownSelector dropdown)
    {
        const float extraHeight = 70f;
        RectTransform transform = dropdown.GetComponent<RectTransform>();
        if (transform != null)
        {
            transform.sizeDelta = new Vector2(transform.sizeDelta.x, transform.sizeDelta.y + extraHeight);
        }

        LayoutElement layout = dropdown.GetComponent<LayoutElement>();
        if (layout == null)
        {
            layout = dropdown.gameObject.AddComponent<LayoutElement>();
        }

        layout.minHeight = layout.minHeight > 0f ? layout.minHeight + extraHeight : 104f;
        layout.preferredHeight = layout.preferredHeight > 0f ? layout.preferredHeight + extraHeight : 104f;
    }

    private static void MoveDropdownControl(HUDSidePanelModuleDropdownSelector dropdown, float offsetY)
    {
        Component dropdownControl = GetComponentField(dropdown, "UIDropdown");
        RectTransform transform = dropdownControl?.GetComponent<RectTransform>();
        if (transform != null)
        {
            transform.anchoredPosition = new Vector2(transform.anchoredPosition.x, transform.anchoredPosition.y + offsetY);
        }
    }

    private static HUDToggleControl FindToggleTemplate()
    {
        HUDToggleControl[] toggles = Resources.FindObjectsOfTypeAll<HUDToggleControl>();
        return toggles.FirstOrDefault(toggle => toggle != null && toggle.gameObject != null);
    }

    private static ILocalizationResolver FindLocalizationResolver(HUDSidePanelModuleDropdownSelector dropdown)
    {
        Component enumSelector = GetComponentField(dropdown, "UIDropdown");
        Component dropdownControl = GetComponentField(enumSelector, "UIDropdown");
        Component valueText = GetComponentField(dropdownControl, "UIValueText");
        Component[] candidates =
        {
            dropdown,
            enumSelector,
            dropdownControl,
            valueText
        };

        foreach (Component candidate in candidates)
        {
            ILocalizationResolver resolver = TryGetLocalizationResolver(candidate);
            if (resolver != null)
            {
                return resolver;
            }
        }

        return null;
    }

    private static Component GetComponentField(Component component, string fieldName)
    {
        if (component == null)
        {
            return null;
        }

        FieldInfo field = FindFieldInHierarchy(component.GetType(), fieldName);
        return field?.GetValue(component) as Component;
    }

    private static ILocalizationResolver TryGetLocalizationResolver(Component component)
    {
        if (component == null)
        {
            return null;
        }

        FieldInfo resolverField =
            FindFieldInHierarchy(component.GetType(), "LocalizationResolver")
            ?? FindFieldInHierarchy(component.GetType(), "Resolver");
        return resolverField?.GetValue(component) as ILocalizationResolver;
    }

    private static FieldInfo FindFieldInHierarchy(Type type, string name)
    {
        while (type != null)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                return field;
            }

            type = type.BaseType;
        }

        return null;
    }

    private static string BuildLocalizedText(string translationId, ILocalizationResolver resolver, string fallback)
    {
        if (resolver == null)
        {
            return fallback;
        }

        try
        {
            return translationId.T().Build(resolver, null);
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    private static GameObject CreateToggleLabel(Transform parent, ILocalizationResolver resolver)
    {
        GameObject label = new GameObject("AutoCompleteToggleLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(parent, false);

        TextMeshProUGUI tmpText = label.GetComponent<TextMeshProUGUI>();
        tmpText.fontSize = 18f;
        tmpText.color = new Color(0.78f, 0.8f, 0.84f, 1f);
        tmpText.alignment = TextAlignmentOptions.MidlineLeft;
        tmpText.raycastTarget = false;

        label.AddComponent<AutoCompleteLocalizedLabel>().Init(
            tmpText,
            resolver,
            "job-signal-receiver.auto-complete-toggle",
            "Auto complete");
        return label;
    }

    private sealed class AutoCompleteLocalizedLabel : MonoBehaviour
    {
        private TextMeshProUGUI Text;
        private ILocalizationResolver Resolver;
        private string TranslationId;
        private string Fallback;

        public void Init(
            TextMeshProUGUI text,
            ILocalizationResolver resolver,
            string translationId,
            string fallback)
        {
            Text = text;
            Resolver = resolver;
            TranslationId = translationId;
            Fallback = fallback;

            Resolver?.OnChanged.Register(UpdateText);
            Resolver?.OnDatabaseChanged.Register(UpdateText);
            UpdateText();
        }

        private void OnDestroy()
        {
            Resolver?.OnChanged.TryUnregister(UpdateText);
            Resolver?.OnDatabaseChanged.TryUnregister(UpdateText);
        }

        private void UpdateText()
        {
            if (Text == null)
            {
                return;
            }

            Text.text = BuildLocalizedText(TranslationId, Resolver, Fallback);
        }
    }
}

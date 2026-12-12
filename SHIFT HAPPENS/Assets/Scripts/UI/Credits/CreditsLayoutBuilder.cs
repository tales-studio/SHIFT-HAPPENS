using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
using ShiftHappens.Localization;
using ShiftHappens.UI;
using Object = UnityEngine.Object;

public readonly struct CreditsBuildResult
{
    public readonly RectTransform ClosingInstance;
    public readonly LayoutElement ClosingGap;

    public CreditsBuildResult(RectTransform closingInstance, LayoutElement closingGap)
    {
        ClosingInstance = closingInstance;
        ClosingGap = closingGap;
    }
}

public readonly struct CreditsLayoutConfig
{
    public readonly RectTransform Content;
    public readonly TMP_Text HeadingTemplate;
    public readonly TMP_Text RoleTemplate;
    public readonly TMP_Text NamesTemplate;
    public readonly TMP_Text TasksTemplate;
    public readonly TMP_Text ClosingTemplate;
    public readonly Image LogoTemplate;
    public readonly string TaskSeparator;
    public readonly float ColumnGap;
    public readonly float SectionSpacing;
    public readonly float EntrySpacing;
    public readonly float MemberSpacing;
    public readonly float LogoSpacing;

    public CreditsLayoutConfig(
        RectTransform content,
        TMP_Text headingTemplate,
        TMP_Text roleTemplate,
        TMP_Text namesTemplate,
        TMP_Text tasksTemplate,
        TMP_Text closingTemplate,
        Image logoTemplate,
        string taskSeparator,
        float columnGap,
        float sectionSpacing,
        float entrySpacing,
        float memberSpacing,
        float logoSpacing)
    {
        Content = content;
        HeadingTemplate = headingTemplate;
        RoleTemplate = roleTemplate;
        NamesTemplate = namesTemplate;
        TasksTemplate = tasksTemplate;
        ClosingTemplate = closingTemplate;
        LogoTemplate = logoTemplate;
        TaskSeparator = taskSeparator;
        ColumnGap = columnGap;
        SectionSpacing = sectionSpacing;
        EntrySpacing = entrySpacing;
        MemberSpacing = memberSpacing;
        LogoSpacing = logoSpacing;
    }
}

public sealed class CreditsLayoutBuilder
{
    private readonly List<GameObject> spawned = new List<GameObject>();
    private readonly List<string> taskBuffer = new List<string>();
    private readonly CreditsLayoutConfig config;

    public CreditsLayoutBuilder(CreditsLayoutConfig config)
    {
        this.config = config;
    }

    public CreditsBuildResult Build(CreditsData data, StickyHeadingController stickyHeadings)
    {
        Clear();
        stickyHeadings.Clear();
        if (data == null) return default;

        for (int i = 0; i < data.sections.Count; i++)
        {
            if (i > 0) Track(Spacer(config.Content, config.SectionSpacing));
            BuildSection(data, data.sections[i], stickyHeadings);
        }

        string closingMessage = Translations.Get(data.closingMessage);
        bool hasMessage = !string.IsNullOrWhiteSpace(closingMessage);
        if (!hasMessage && config.LogoTemplate == null) return default;

        GameObject gap = Spacer(config.Content, Mathf.Max(1f, config.SectionSpacing));
        Track(gap);
        LayoutElement closingGap = gap.GetComponent<LayoutElement>();

        RectTransform closingInstance = CreateClosingBlock();
        Track(closingInstance.gameObject);

        if (hasMessage) Spawn(config.ClosingTemplate != null ? config.ClosingTemplate : config.HeadingTemplate, closingMessage, closingInstance);
        if (config.LogoTemplate != null) SpawnLogo(data, closingInstance);

        return new CreditsBuildResult(closingInstance, closingGap);
    }

    public void Clear()
    {
        for (int i = 0; i < spawned.Count; i++)
        {
            GameObject item = spawned[i];
            if (item == null) continue;
            item.SetActive(false);
            Object.Destroy(item);
        }

        spawned.Clear();
    }

    private RectTransform CreateClosingBlock()
    {
        RectTransform block = CreateChild("Closing", config.Content);
        block.pivot = new Vector2(0.5f, 1f);

        VerticalLayoutGroup layout = block.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = config.LogoSpacing;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return block;
    }

    private void SpawnLogo(CreditsData data, Transform parent)
    {
        Image logo = Object.Instantiate(config.LogoTemplate, parent);
        logo.gameObject.SetActive(true);

        if (data.studioLogo == null) return;

        logo.sprite = data.studioLogo;
        logo.type = Image.Type.Simple;
        logo.color = Color.white;
        logo.preserveAspect = true;

        foreach (TMP_Text label in logo.GetComponentsInChildren<TMP_Text>(true))
            label.gameObject.SetActive(false);
    }

    private void BuildSection(CreditsData data, CreditsData.Section section, StickyHeadingController stickyHeadings)
    {
        RectTransform row = CreateRow();
        Track(row.gameObject);

        float columnWidth = Mathf.Max(0f, (config.Content.rect.width - config.ColumnGap) * 0.5f);

        RectTransform headingColumn = CreateChild("HeadingColumn", row);
        LayoutElement headingElement = headingColumn.gameObject.AddComponent<LayoutElement>();
        headingElement.flexibleWidth = 1f;

        RectTransform entriesColumn = CreateChild("EntriesColumn", row);
        entriesColumn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        VerticalLayoutGroup entriesLayout = entriesColumn.gameObject.AddComponent<VerticalLayoutGroup>();
        entriesLayout.childAlignment = TextAnchor.UpperLeft;
        entriesLayout.childControlWidth = true;
        entriesLayout.childControlHeight = true;
        entriesLayout.childForceExpandWidth = true;
        entriesLayout.childForceExpandHeight = false;

        string headingText = Translations.Get(section.heading);
        TMP_Text heading = string.IsNullOrWhiteSpace(headingText) ? null : Spawn(config.HeadingTemplate, headingText, headingColumn);
        if (heading != null)
        {
            heading.horizontalAlignment = HorizontalAlignmentOptions.Right;
            float height = heading.GetPreferredValues(headingText, columnWidth, 0f).y;
            headingElement.minHeight = height;

            RectTransform headingRect = heading.rectTransform;
            headingRect.anchorMin = new Vector2(0f, 1f);
            headingRect.anchorMax = new Vector2(1f, 1f);
            headingRect.pivot = new Vector2(0.5f, 1f);
            headingRect.sizeDelta = new Vector2(0f, height);
            headingRect.anchoredPosition = Vector2.zero;

            stickyHeadings.Add(row, headingRect, height);
        }

        for (int j = 0; j < section.entries.Count; j++)
        {
            CreditsData.Entry entry = section.entries[j];
            if (j > 0) Spacer(entriesColumn, config.EntrySpacing);

            string role = Translations.Get(entry.role);
            if (!string.IsNullOrWhiteSpace(role)) AlignLeft(Spawn(config.RoleTemplate, role, entriesColumn));

            for (int k = 0; k < entry.members.Count; k++)
            {
                CreditsData.Member member = entry.members[k];
                if (k > 0) Spacer(entriesColumn, config.MemberSpacing);

                if (!string.IsNullOrWhiteSpace(member.name)) AlignLeft(Spawn(config.NamesTemplate, member.name, entriesColumn));

                string tasks = JoinTasks(member.tasks);
                if (tasks.Length > 0) AlignLeft(Spawn(config.TasksTemplate != null ? config.TasksTemplate : config.RoleTemplate, tasks, entriesColumn));
            }
        }

        for (int a = 0; a < section.assets.Count; a++)
        {
            if (a > 0 || section.entries.Count > 0) Spacer(entriesColumn, config.EntrySpacing);
            BuildAsset(data, section.assets[a], entriesColumn);
        }
    }

    private void BuildAsset(CreditsData data, CreditsData.ThirdPartyAsset asset, Transform column)
    {
        if (!string.IsNullOrWhiteSpace(asset.assetName)) AlignLeft(Spawn(config.RoleTemplate, asset.assetName, column));
        if (!string.IsNullOrWhiteSpace(asset.author)) AlignLeft(Spawn(config.NamesTemplate, Formatted(data.authorFormat, asset.author), column));
        if (!string.IsNullOrWhiteSpace(asset.license)) AlignLeft(Spawn(config.TasksTemplate != null ? config.TasksTemplate : config.RoleTemplate, Formatted(data.licenseFormat, asset.license), column));
    }

    private static string Formatted(LocalizedString format, string value)
    {
        string trimmed = value.Trim();
        return Translations.FormatOr(format, trimmed, trimmed);
    }

    private string JoinTasks(List<LocalizedString> tasks)
    {
        taskBuffer.Clear();
        for (int i = 0; i < tasks.Count; i++)
        {
            string text = Translations.Get(tasks[i]);
            if (!string.IsNullOrWhiteSpace(text)) taskBuffer.Add(text.Trim());
        }

        return string.Join(config.TaskSeparator, taskBuffer);
    }

    private RectTransform CreateRow()
    {
        RectTransform row = CreateChild("Section", config.Content);
        row.pivot = new Vector2(0.5f, 1f);

        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = config.ColumnGap;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        return row;
    }

    private static RectTransform CreateChild(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static TMP_Text Spawn(TMP_Text template, string text, Transform parent)
    {
        if (template == null) return null;

        TMP_Text instance = Object.Instantiate(template, parent);
        instance.text = text;
        instance.gameObject.SetActive(true);
        return instance;
    }

    private static void AlignLeft(TMP_Text text)
    {
        if (text != null) text.horizontalAlignment = HorizontalAlignmentOptions.Left;
    }

    private static GameObject Spacer(Transform parent, float height)
    {
        if (height <= 0f) return null;

        RectTransform spacer = CreateChild("Spacer", parent);
        spacer.gameObject.AddComponent<LayoutElement>().minHeight = height;
        return spacer.gameObject;
    }

    private void Track(GameObject item)
    {
        if (item != null) spawned.Add(item);
    }
}

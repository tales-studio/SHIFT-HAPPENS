using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

[CreateAssetMenu(fileName = "Credits", menuName = "Shift Happens/Credits Data")]
public class CreditsData : ScriptableObject
{
    [Serializable]
    public class Member
    {
        public string name;
        public List<LocalizedString> tasks = new List<LocalizedString>();
    }

    [Serializable]
    public class Entry
    {
        public LocalizedString role;
        public List<Member> members = new List<Member>();
    }

    [Serializable]
    public class ThirdPartyAsset
    {
        public string assetName;
        public string author;
        public string license;
    }

    [Serializable]
    public class Section
    {
        public LocalizedString heading;
        public List<Entry> entries = new List<Entry>();
        public List<ThirdPartyAsset> assets = new List<ThirdPartyAsset>();
    }

    public List<Section> sections = new List<Section>();
    public LocalizedString authorFormat;
    public LocalizedString licenseFormat;
    public LocalizedString closingMessage;
    public Sprite studioLogo;
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Local Top 10, saved on this computer (PlayerPrefs).
// Only players who escape with enough points get in: no risk, no reward.
// Ordered by points, then by time left (faster escape wins a tie).
public static class Leaderboard
{
    public const int Size = 10;
    public const int MaxNameLength = 12;
    const string Key = "LastShopRanking";

    [Serializable]
    public class Entry
    {
        public string name;
        public int points;
        public float timeLeft;
    }

    [Serializable]
    class Data
    {
        public List<Entry> entries = new List<Entry>();
    }

    public static List<Entry> Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        if (string.IsNullOrEmpty(json)) return new List<Entry>();
        Data data = JsonUtility.FromJson<Data>(json);
        return data != null && data.entries != null ? data.entries : new List<Entry>();
    }

    static void Save(List<Entry> entries)
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(new Data { entries = entries }));
        PlayerPrefs.Save();
    }

    static int Compare(Entry a, Entry b)
    {
        if (a.points != b.points) return b.points.CompareTo(a.points);
        return b.timeLeft.CompareTo(a.timeLeft);
    }

    // Would this score make the Top 10?
    public static bool Qualifies(int points, float timeLeft)
    {
        List<Entry> list = Load();
        if (list.Count < Size) return true;
        Entry last = list[list.Count - 1];
        return Compare(new Entry { points = points, timeLeft = timeLeft }, last) < 0;
    }

    // Adds the score and returns its position (0 = first), or -1 if it didn't make it
    public static int Add(string name, int points, float timeLeft)
    {
        name = string.IsNullOrWhiteSpace(name) ? "PLAYER" : name.Trim();
        if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength);

        Entry entry = new Entry { name = name.ToUpperInvariant(), points = points, timeLeft = timeLeft };
        List<Entry> list = Load();
        list.Add(entry);
        list.Sort(Compare);
        if (list.Count > Size) list.RemoveRange(Size, list.Count - Size);
        Save(list);
        return list.IndexOf(entry);
    }
}

// The Top 10 table, used by the main menu and the end screen
public class RankingTable
{
    readonly Text[] rank = new Text[Leaderboard.Size];
    readonly Text[] names = new Text[Leaderboard.Size];
    readonly Text[] points = new Text[Leaderboard.Size];
    readonly Text[] times = new Text[Leaderboard.Size];
    readonly Text empty;

    public RankingTable(Transform parent, Vector2 center, float width, int fontSize)
    {
        float lineHeight = fontSize * 1.45f;
        float top = center.y + lineHeight * (Leaderboard.Size - 1) / 2f;
        for (int i = 0; i < Leaderboard.Size; i++)
        {
            float y = top - i * lineHeight;
            rank[i] = Cell(parent, center.x - width * 0.44f, y, width * 0.12f, fontSize, TextAnchor.MiddleRight);
            names[i] = Cell(parent, center.x - width * 0.12f, y, width * 0.48f, fontSize, TextAnchor.MiddleLeft);
            points[i] = Cell(parent, center.x + width * 0.24f, y, width * 0.2f, fontSize, TextAnchor.MiddleRight);
            times[i] = Cell(parent, center.x + width * 0.42f, y, width * 0.16f, fontSize, TextAnchor.MiddleRight);
        }
        empty = UIBuilder.Label(parent, "No one has escaped yet.\nBe the first!", fontSize, TextAnchor.MiddleCenter, UIBuilder.TextColor);
        UIBuilder.Place(empty.rectTransform, new Vector2(0.5f, 0.5f), center, new Vector2(width, lineHeight * 3));
    }

    static Text Cell(Transform parent, float x, float y, float w, int size, TextAnchor anchor)
    {
        Text t = UIBuilder.Label(parent, "", size, anchor, UIBuilder.TextColor);
        UIBuilder.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(w, size * 1.4f));
        return t;
    }

    // highlight = row to paint gold (the score just saved), -1 for none
    public void Refresh(int highlight)
    {
        List<Leaderboard.Entry> list = Leaderboard.Load();
        empty.gameObject.SetActive(list.Count == 0);
        for (int i = 0; i < Leaderboard.Size; i++)
        {
            bool has = i < list.Count;
            Color c = i == highlight ? UIBuilder.Gold : (i == 0 ? UIBuilder.Ice : UIBuilder.TextColor);
            rank[i].text = has ? (i + 1) + "." : "";
            names[i].text = has ? list[i].name : "";
            points[i].text = has ? list[i].points + " pts" : "";
            int t = has ? Mathf.FloorToInt(list[i].timeLeft) : 0;
            times[i].text = has ? (t / 60) + ":" + (t % 60).ToString("00") : "";
            rank[i].color = names[i].color = points[i].color = times[i].color = c;
        }
    }
}

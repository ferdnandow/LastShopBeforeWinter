using System;
using System.Globalization;
using System.IO;
using UnityEngine;

// Saves one line per match to a CSV file, for the playtest part of the report.
// Windows: C:\Users\<you>\AppData\LocalLow\DefaultCompany\LastShopBeforeWinter\playtest_log.csv
// (the exact path is printed in the Console at the end of every match)
public static class PlaytestLog
{
    const string Header = "date,result,cause,points,items,bag_kg,seconds_played,zombies,lives_left,exit_tries_low_points";

    public static string FilePath => Path.Combine(Application.persistentDataPath, "playtest_log.csv");

    public static void Write(bool won, string cause, int points, int items, float bagKg,
                             float secondsPlayed, int zombies, int livesLeft, int lowExitTries)
    {
        try
        {
            CultureInfo inv = CultureInfo.InvariantCulture;   // dots for decimals, even on a PT/IE Windows
            string line = string.Join(",",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", inv),
                won ? "WIN" : "LOSE",
                cause,
                points.ToString(inv),
                items.ToString(inv),
                bagKg.ToString("0.0", inv),
                secondsPlayed.ToString("0", inv),
                zombies.ToString(inv),
                livesLeft.ToString(inv),
                lowExitTries.ToString(inv));

            bool isNew = !File.Exists(FilePath);
            using (StreamWriter w = new StreamWriter(FilePath, true))
            {
                if (isNew) w.WriteLine(Header);
                w.WriteLine(line);
            }
            Debug.Log("Playtest log saved: " + FilePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not write the playtest log: " + e.Message);
        }
    }
}

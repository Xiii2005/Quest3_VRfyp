using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Events;

namespace ForestGarden
{
    public sealed class GardenSession : MonoBehaviour
    {
        public enum StudyGroup { Control, Experimental }
        public enum GrowthMistPolicy { FirstFlowerInZone, EveryFlower }

        public StudyGroup studyGroup = StudyGroup.Control;
        public GrowthMistPolicy growthMistPolicy = GrowthMistPolicy.FirstFlowerInZone;
        public string sessionCode = "pilot";
        public ArduinoMistController mistController;
        public Transform playerHead;
        public GardenPot[] pots = new GardenPot[0];
        public GardenSeed[] seeds = new GardenSeed[0];
        public Transform pickedFlowersRoot;
        [Min(5f)] public float scentInterval = 12f;
        public bool writeExperimentLog = true;
        public AudioSource feedbackSource;
        public AudioClip plantingClip;
        public AudioClip pickClip;
        public AudioClip smellClip;
        public AudioSource growthSource;
        public AudioClip growthClip;
        public UnityEvent onFirstFlowerPicked = new UnityEvent();
        public UnityEvent onAllFlowersPicked = new UnityEvent();

        public int SmellRequests { get; private set; }
        public int GrowthRequests { get; private set; }
        public int CommandsSent { get; private set; }
        public int FlowersPicked => picked.Count;
        public string LogPath { get; private set; }
        public float CooldownRemaining => Mathf.Max(0f, nextScentTime - Time.realtimeSinceStartup);
        public bool CanRequestSmell => CooldownRemaining <= 0f;

        readonly HashSet<string> grown = new HashSet<string>();
        readonly HashSet<string> picked = new HashSet<string>();
        readonly HashSet<string> growing = new HashSet<string>();
        float nextScentTime;
        readonly System.Diagnostics.Stopwatch sessionClock = new System.Diagnostics.Stopwatch();
        string runId;
        bool logFailed;

        void Awake()
        {
            sessionClock.Restart();
            runId = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
            if (writeExperimentLog)
            {
                try
                {
                    string directory = Path.Combine(Application.persistentDataPath, "FlowerGardenLogs");
                    Directory.CreateDirectory(directory);
                    LogPath = Path.Combine(directory, "garden_" + runId + ".csv");
                    File.WriteAllText(LogPath, "run,session,group,utc,elapsed,event,flower,attempt,result,device_message\n", Encoding.UTF8);
                }
                catch (Exception e) { DisableLog(e); }
            }
            if (mistController != null) mistController.MessageReceived += OnArduinoMessage;
            Record("session_started", "", 0, "ready");
        }

        public void FlowerGrowing(string flowerId)
        {
            if (!growing.Add(flowerId)) return;
            Record("watering_complete", flowerId, 0, "growing");
            if (growthSource != null && growthClip != null && !growthSource.isPlaying)
            {
                growthSource.clip = growthClip;
                growthSource.loop = true;
                growthSource.Play();
            }
        }

        void FinishGrowth(string flowerId)
        {
            growing.Remove(flowerId);
            if (growing.Count == 0 && growthSource != null) growthSource.Stop();
        }

        public void FlowerSprouted(string flowerId)
        {
            FinishGrowth(flowerId);
            Record("flower_sprouted", flowerId, 0, "awaiting_second_watering");
        }

        public void FlowerBloomed(string flowerId)
        {
            if (!grown.Add(flowerId)) return;
            FinishGrowth(flowerId);
            Record("flower_bloomed", flowerId, 0, "complete");
            if (growthMistPolicy == GrowthMistPolicy.FirstFlowerInZone && grown.Count > 1) return;
            GrowthRequests++;
            RequestMist("growth", flowerId, 0);
        }

        public bool TrySmell(string flowerId, int attempt)
        {
            if (!CanRequestSmell) return false;
            SmellRequests++;
            RequestMist("smell", flowerId, attempt);
            PlayFeedback(smellClip);
            return true;
        }

        void RequestMist(string kind, string flowerId, int attempt)
        {
            nextScentTime = Time.realtimeSinceStartup + scentInterval;
            Record(kind + "_request", flowerId, attempt, "accepted");
            if (studyGroup == StudyGroup.Control)
            {
                Record(kind + "_output", flowerId, attempt, "control_no_mist");
                return;
            }
            string result = "controller_not_assigned";
            bool sent = mistController != null && mistController.TryDiffuseForFiveSeconds(out result);
            if (sent) CommandsSent++;
            Record(kind + "_output", flowerId, attempt, sent ? "command_sent" : result);
        }

        public void FlowerPicked(string flowerId)
        {
            if (!picked.Add(flowerId)) return;
            Record("flower_picked", flowerId, 0, "complete");
            PlayFeedback(pickClip);
            if (picked.Count == 1) onFirstFlowerPicked.Invoke();
            if (pots.Length > 0 && picked.Count == pots.Length) onAllFlowersPicked.Invoke();
        }

        public void PlayFeedback(AudioClip clip)
        {
            if (feedbackSource != null && clip != null) feedbackSource.PlayOneShot(clip);
        }

        public void Record(string eventName, string flowerId, int attempt, string result, string deviceMessage = "")
        {
            if (!writeExperimentLog || logFailed || string.IsNullOrEmpty(LogPath)) return;
            try
            {
                string[] fields = { runId, sessionCode, studyGroup.ToString(), DateTime.UtcNow.ToString("O"),
                    sessionClock.Elapsed.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture),
                    eventName, flowerId, attempt.ToString(CultureInfo.InvariantCulture), result, deviceMessage };
                for (int i = 0; i < fields.Length; i++) fields[i] = "\"" + fields[i].Replace("\"", "\"\"") + "\"";
                File.AppendAllText(LogPath, string.Join(",", fields) + "\n", Encoding.UTF8);
            }
            catch (Exception e) { DisableLog(e); }
        }

        void DisableLog(Exception e)
        {
            logFailed = true;
            Debug.LogWarning("Garden log unavailable: " + e.Message, this);
        }

        void OnArduinoMessage(string message) => Record("arduino_reply", "", 0, "unattributed_device_reply", message);

        void OnDestroy()
        {
            Record("session_ended", "", 0, "closed");
            if (mistController != null) mistController.MessageReceived -= OnArduinoMessage;
        }
    }
}

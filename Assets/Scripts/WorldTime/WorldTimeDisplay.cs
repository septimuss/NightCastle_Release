using System.Collections;
using System.Collections.Generic;
using System;
using TMPro;
using UnityEngine;

namespace WorldTime
{
    public class WorldTimeDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text time;
        [SerializeField] private TMP_Text days;
        private string hour;
        private string day;

        private void Start()
        {
            WorldTime.Instance.WorldTimeChanged += OnWorldTimeChanged;
            RefreshTimeLabels();
        }

        private void OnDestroy()
        {
            // 구독 해제 (메모리 누수 방지)
            if (WorldTime.Instance != null)
            {
                WorldTime.Instance.WorldTimeChanged -= OnWorldTimeChanged;
            }
        }

        private void OnWorldTimeChanged(object sender, TimeSpan newTime)
        {
            time.SetText(WorldTime.Instance.currentTime.timeSpan.Hours.ToString() + hour);
            days.SetText(WorldTime.Instance.currentTime.days.ToString() + day);
        }
        public void RefreshTimeLabels()
        {
            hour = Parser.Instance.FindStringByEnum("LABEL_HOUR");
            day = Parser.Instance.FindStringByEnum("LABEL_DAY");

            if (WorldTime.Instance != null)
            {
                time.SetText(WorldTime.Instance.currentTime.timeSpan.Hours.ToString() + hour);
                days.SetText(WorldTime.Instance.currentTime.days.ToString() + day);
            }
        }
    }
    
}



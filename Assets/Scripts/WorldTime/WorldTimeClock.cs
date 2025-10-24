using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;

namespace WorldTime
{
    public class WorldTimeClock : MonoBehaviour
    {
        private RectTransform clockTransform;

        private void Awake()
        {
            clockTransform = GetComponent<RectTransform>();
        }
        private void Start()
        {
            WorldTime.Instance.WorldTimeChanged += OnWorldTimeChanged;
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
            Quaternion currentRotation = clockTransform.rotation;
            Vector3 eulerAngles = currentRotation.eulerAngles;
            eulerAngles.z = (float)newTime.TotalMinutes * 0.25f;
            clockTransform.rotation = Quaternion.Euler(eulerAngles);
        }
    }
}



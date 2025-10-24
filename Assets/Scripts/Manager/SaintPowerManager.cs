using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
public class SaintPowerManager : Singleton<SaintPowerManager>
{
    public float currentSaintPower;
    private float modifier = 0.1f;
    public float maxSaintPower = 100f;
    private float sp;
    private void Start()
    {
        //CleanUpSaintPower();
        currentSaintPower = 100;
        AddSaintPowerEvent();
    }
    public void AddSaintPowerEvent()
    {
        WorldTime.WorldTime.Instance.WorldTimeChanged += SaintPowerGenerate;
    }
    private void OnDestroy()
    {
        if(WorldTime.WorldTime.Instance != null)
        {
            WorldTime.WorldTime.Instance.WorldTimeChanged -= SaintPowerGenerate;
        }
    }
    private void SaintPowerGenerate(object sender, TimeSpan newTime)
    {
        if(currentSaintPower < maxSaintPower)
        {
            currentSaintPower += modifier;
        }
    }
    public void SaintPowerCalcutate(float _value, bool _add)
    {
        if (_add)
        {
            sp = currentSaintPower;
            sp += _value;
            if (sp > maxSaintPower)
            {
                currentSaintPower = maxSaintPower;
            }
            else
            {
                currentSaintPower = sp;
                sp = 0f;
            }
        }
        else
        {
            sp = currentSaintPower;
            sp -= _value;
            if (sp < 0)
            {
                currentSaintPower = 0f;
            }
            else
            {
                currentSaintPower = sp;
                sp = 0f;
            }
        }
    }

    public void CleanUpSaintPower()
    {
        currentSaintPower = 0f;
    }
}

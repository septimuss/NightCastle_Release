using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;

public class VRCameraShakeManager : Singleton<VRCameraShakeManager>
{
    [SerializeField] private float globalShakeForce = 0.5f;
    public CinemachineImpulseListener impulseListener;
    private CinemachineImpulseDefinition impulseDefinition;

    public void VRCameraShake(CinemachineImpulseSource impuse)
    {

        impuse.GenerateImpulseWithForce(globalShakeForce);
    }

    public void ScreenShakeFromProfile(ScreenShakeProfile profile,CinemachineImpulseSource impulse)
    {
        //apply settings
        SetupScreenShakeSettings(profile, impulse);

        //screen shake
        impulse.GenerateImpulseWithForce(profile.impactForce);
    }
    private void SetupScreenShakeSettings(ScreenShakeProfile profile, CinemachineImpulseSource impulse)
    {
        impulseDefinition = impulse.m_ImpulseDefinition;

        //change the impulse source settings
        impulseDefinition.m_ImpulseDuration = profile.impactTime;
        impulse.m_DefaultVelocity = profile.defaultVelocity;
        impulseDefinition.m_CustomImpulseShape = profile.impulseCurve;

        //change the impulse listener settings
        if (!impulseListener) return;
        impulseListener.m_ReactionSettings.m_AmplitudeGain = profile.listenerAmplitude;
        impulseListener.m_ReactionSettings.m_FrequencyGain = profile.listenerFrequency;
        impulseListener.m_ReactionSettings.m_Duration = profile.listenerDuration;
    }
}

[System.Serializable]
public class Option
{
    public int language;
    public float bgmVolume = 0.8f;
    public float sfxVolume = 0.8f;

    // 입력 리바인드 오버라이드(JSON)
    public string bindingsJson; // null 또는 "" 가능
}


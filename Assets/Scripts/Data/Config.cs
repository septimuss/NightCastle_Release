using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Config
{
    public Ekey key;
    public EDir dir;
    public string value;
}

public enum Ekey
{
    INTRO_CHARACTER,
    START_CHARACTER,
    DEFAULT_SP_REGENE,
    PATH_ITEM_SPRITE,
    PATH_FACE_SPRITE,
    INTRO_POSITION_X,
    INTRO_POSITION_Y,
    START_POSITION_X,
    START_POSITION_Y,
    LOAD_POSITION_X,
    LOAD_POSITION_Y,
    INN_POSITION_X,
    INN_POSITION_Y,
    SMITH_POSITION_X,
    SMITH_POSITION_Y,
    LABS_POSITION_X,
    LABS_POSITION_Y
}

public enum EDir
{
    up,
    down,
    right,
    left,
    horizontal,
    vertical,
}

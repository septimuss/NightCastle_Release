using UnityEngine;

public class ObjectMoverSwitch : MonoBehaviour
{
    [SerializeField] private string objectMoverName;
    [SerializeField] private bool moveToTarget;
    [SerializeField] private bool moveToOrigin;
    [SerializeField] private bool setToTarget;
    [SerializeField] private bool setToOrigin;
    private ObjectMover mover;

    private void Start()
    {

    }

    void OnEnable()
    {
        if (mover == null)
        {
            GameObject objMover = GameObject.Find(objectMoverName);
            objMover.TryGetComponent(out mover);
        }
        if (moveToTarget)
        {
            mover.MoveToTarget();
        }
        if (moveToOrigin)
        {
            mover.MoveToOriginal();
        }
        if (setToTarget)
        {
            mover.SetToTarget();
        }
        if (setToOrigin)
        {
            mover.SetToOriginal();
        }
    }
}

using System;

public sealed class TwoHandRowingGesture
{
    public float minimumSpeed = 0.12f;
    public float minimumStroke = 0.06f;
    public float recoveryDistance = 0.06f;
    public bool StrokeStarted { get; private set; }

    private float pullDistance;
    private float returnDistance;
    private bool pulling;

    public float Sample(float leftPull, float rightPull, float deltaTime, bool allowed)
    {
        StrokeStarted = false;
        if (!allowed || deltaTime <= 0f || deltaTime > 0.1f)
        {
            Reset();
            return 0f;
        }

        float recovery = Math.Min(-leftPull, -rightPull);
        if (recovery > 0f)
        {
            if (!pulling) pullDistance = Math.Max(0f, pullDistance - recovery);
            returnDistance += recovery;
            if (returnDistance >= recoveryDistance) Reset();
            return 0f;
        }

        float pull = Math.Min(leftPull, rightPull);
        if (pull <= 0f || pull / deltaTime < minimumSpeed) return 0f;
        returnDistance = 0f;
        pullDistance += pull;
        if (!pulling && pullDistance >= minimumStroke)
        {
            pulling = true;
            StrokeStarted = true;
        }
        return pulling ? pull : 0f;
    }

    public void Reset()
    {
        pullDistance = 0f;
        returnDistance = 0f;
        pulling = false;
        StrokeStarted = false;
    }
}

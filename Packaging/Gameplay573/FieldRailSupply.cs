using UnityEngine;

public static class FieldRailSupply
{
    public static Vector3 AlignLanding(DeathTrain train, Vector3 landing)
    {
        landing.x = train.CenterOfTrackAt(landing.z);
        return landing;
    }

    public static void Fly(DeathTrain train, Transform plane, Vector3 landing, int direction, float age)
    {
        float seconds = age - 7f;
        float z = landing.z + direction * seconds * 24f;
        var position = new Vector3(train.CenterOfTrackAt(z), landing.y + 27f + .18f * seconds * seconds, z);
        var forward = new Vector3(train.CenterOfTrackAt(z + direction) - position.x, seconds * .015f, direction);
        plane.SetPositionAndRotation(position, Quaternion.LookRotation(forward));
    }
}

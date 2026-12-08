using System.Collections.Generic;

/// <summary>
/// 퍼즐 2 데이터. 서버가 정한 시드 하나로 양쪽 클라이언트가 같은 값을 결정적으로 만든다.
/// 공원 쪽 자유이용권에는 환자 번호만, 병원 쪽 명부에는 (환자 번호 → 병실) 목록이 나온다.
/// </summary>
public static class PatientData
{
    public const int Count = 6;

    public static void Generate(int seed, out int[] patientIds, out int[] rooms, out int target)
    {
        var rng = new System.Random(seed);
        patientIds = new int[Count];
        rooms = new int[Count];
        var usedIds = new HashSet<int>();
        var usedRooms = new HashSet<int>();

        for (int i = 0; i < Count; i++)
        {
            int id;
            do { id = rng.Next(100, 1000); } while (!usedIds.Add(id));
            patientIds[i] = id;

            int room;
            do { room = rng.Next(1, 5) * 100 + rng.Next(1, 13); } while (!usedRooms.Add(room));
            rooms[i] = room;
        }

        target = rng.Next(Count);
    }
}

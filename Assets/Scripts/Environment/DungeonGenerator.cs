using System.Collections.Generic;
using UnityEngine;

namespace DungeonAI.Environment
{
    /// <summary>
    /// 절차적 던전 생성 - 그리드 기반 방과 복도
    /// 커리큘럼 학습을 위한 크기 조절 가능
    /// </summary>
    public class DungeonGenerator : MonoBehaviour
    {
        #region Enums

        public enum DungeonSize
        {
            Small = 5,   // 5x5
            Medium = 8,  // 8x8
            Large = 12   // 12x12
        }

        public enum TileType
        {
            Wall = 0,
            Floor = 1,
            Spawn = 2
        }

        #endregion

        #region Serialized Fields

        [SerializeField] private DungeonSize dungeonSize = DungeonSize.Medium;
        [SerializeField] private int roomCount = 8;
        [SerializeField] private int minRoomSize = 4;
        [SerializeField] private int maxRoomSize = 8;
        [SerializeField] private float tileSize = 1f;
        [SerializeField] private GameObject wallPrefab;
        [SerializeField] private GameObject floorPrefab;
        [SerializeField] private float seed = 0; // 0이면 랜덤

        #endregion

        #region Private Fields

        private TileType[,] dungeonGrid;
        private List<Room> rooms = new List<Room>();
        private int gridWidth;
        private int gridHeight;
        private Random.State randomState;

        #endregion

        #region Nested Classes

        /// <summary>던전의 방 정보</summary>
        private class Room
        {
            public int x;
            public int y;
            public int width;
            public int height;

            public Room(int x, int y, int w, int h)
            {
                this.x = x;
                this.y = y;
                this.width = w;
                this.height = h;
            }

            public bool Overlaps(Room other)
            {
                return !(x + width < other.x || other.x + other.width < x ||
                         y + height < other.y || other.y + other.height < y);
            }

            public Vector2 GetCenter()
            {
                return new Vector2(x + width / 2f, y + height / 2f);
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 던전 생성
        /// </summary>
        public void GenerateDungeon()
        {
            // 이전 던전 제거
            ClearDungeon();

            // 랜덤 시드 설정
            if (seed == 0)
                Random.InitState((int)System.DateTime.Now.Ticks);
            else
                Random.InitState((int)seed);

            gridWidth = (int)dungeonSize;
            gridHeight = (int)dungeonSize;

            // 그리드 초기화 (모두 벽)
            dungeonGrid = new TileType[gridWidth, gridHeight];
            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    dungeonGrid[x, y] = TileType.Wall;
                }
            }

            // 방 생성
            GenerateRooms();

            // 방들을 복도로 연결
            ConnectRooms();

            // 렌더링
            RenderDungeon();

            Debug.Log($"던전 생성 완료: {gridWidth}x{gridHeight}, 방 {rooms.Count}개");
        }

        /// <summary>
        /// 던전 크기 설정
        /// </summary>
        public void SetDungeonSize(DungeonSize size)
        {
            dungeonSize = size;
        }

        /// <summary>
        /// 플레이어 스폰 지점 반환
        /// </summary>
        public Vector3 GetPlayerSpawnPoint()
        {
            if (rooms.Count == 0)
                return transform.position;

            Room startRoom = rooms[0];
            Vector2 center = startRoom.GetCenter();
            return transform.position + new Vector3(center.x * tileSize, center.y * tileSize, 0);
        }

        /// <summary>
        /// 에이전트 스폰 지점들 반환
        /// </summary>
        public List<Vector3> GetAgentSpawnPoints(int count)
        {
            List<Vector3> spawnPoints = new List<Vector3>();

            if (rooms.Count == 0)
                return spawnPoints;

            // 플레이어 방을 제외한 다른 방들에서 스폰 지점 선택
            for (int i = 0; i < Mathf.Min(count, rooms.Count - 1); i++)
            {
                Room room = rooms[i + 1];
                Vector2 center = room.GetCenter();
                Vector3 spawnPoint = transform.position + new Vector3(center.x * tileSize, center.y * tileSize, 0);
                spawnPoints.Add(spawnPoint);
            }

            // 필요한 만큼 반복해서 추가
            while (spawnPoints.Count < count)
            {
                Room room = rooms[Random.Range(1, rooms.Count)];
                Vector2 center = room.GetCenter();
                Vector3 spawnPoint = transform.position + new Vector3(center.x * tileSize, center.y * tileSize, 0);
                spawnPoints.Add(spawnPoint);
            }

            return spawnPoints;
        }

        /// <summary>
        /// 모든 바닥 타일 위치 반환
        /// </summary>
        public List<Vector3> GetFloorTiles()
        {
            List<Vector3> floorTiles = new List<Vector3>();

            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    if (dungeonGrid[x, y] != TileType.Wall)
                    {
                        Vector3 tilePos = transform.position + new Vector3(x * tileSize, y * tileSize, 0);
                        floorTiles.Add(tilePos);
                    }
                }
            }

            return floorTiles;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 방 생성 (이진 공간 분할 알고리즘)
        /// </summary>
        private void GenerateRooms()
        {
            rooms.Clear();

            // 초기 방 영역으로 시작
            List<Rect> spaces = new List<Rect> { new Rect(0, 0, gridWidth, gridHeight) };

            // 재귀적으로 공간 분할
            for (int i = 0; i < roomCount; i++)
            {
                Rect newSpace = spaces[Random.Range(0, spaces.Count)];
                Rect[] splitSpaces = SplitSpace(newSpace);

                if (splitSpaces != null)
                {
                    spaces.Remove(newSpace);
                    spaces.AddRange(splitSpaces);
                }
            }

            // 최종 공간들을 방으로 변환
            foreach (Rect space in spaces)
            {
                int roomWidth = Random.Range(minRoomSize, Mathf.Min(maxRoomSize + 1, (int)space.width - 1));
                int roomHeight = Random.Range(minRoomSize, Mathf.Min(maxRoomSize + 1, (int)space.height - 1));
                int roomX = (int)space.x + Random.Range(0, (int)(space.width - roomWidth));
                int roomY = (int)space.y + Random.Range(0, (int)(space.height - roomHeight));

                Room room = new Room(roomX, roomY, roomWidth, roomHeight);
                rooms.Add(room);

                // 그리드에 방 표시
                CarveRoom(room);
            }
        }

        /// <summary>
        /// 공간을 분할
        /// </summary>
        private Rect[] SplitSpace(Rect space)
        {
            if (space.width <= minRoomSize * 2 || space.height <= minRoomSize * 2)
                return null;

            bool splitHorizontal = Random.value > 0.5f;

            if (splitHorizontal)
            {
                float splitY = Random.Range(minRoomSize, space.height - minRoomSize);
                Rect top = new Rect(space.x, space.y, space.width, splitY);
                Rect bottom = new Rect(space.x, space.y + splitY, space.width, space.height - splitY);
                return new[] { top, bottom };
            }
            else
            {
                float splitX = Random.Range(minRoomSize, space.width - minRoomSize);
                Rect left = new Rect(space.x, space.y, splitX, space.height);
                Rect right = new Rect(space.x + splitX, space.y, space.width - splitX, space.height);
                return new[] { left, right };
            }
        }

        /// <summary>
        /// 그리드에 방 파기
        /// </summary>
        private void CarveRoom(Room room)
        {
            for (int x = room.x; x < room.x + room.width; x++)
            {
                for (int y = room.y; y < room.y + room.height; y++)
                {
                    if (x >= 0 && x < gridWidth && y >= 0 && y < gridHeight)
                        dungeonGrid[x, y] = TileType.Floor;
                }
            }
        }

        /// <summary>
        /// 방들을 복도로 연결
        /// </summary>
        private void ConnectRooms()
        {
            // 인접한 방들을 연결
            for (int i = 0; i < rooms.Count - 1; i++)
            {
                Room room1 = rooms[i];
                Room room2 = rooms[i + 1];

                Vector2 center1 = room1.GetCenter();
                Vector2 center2 = room2.GetCenter();

                // L자형 복도 생성
                CarveHorizontalTunnel((int)center1.x, (int)center2.x, (int)center1.y);
                CarveVerticalTunnel((int)center2.x, (int)center1.y, (int)center2.y);
            }
        }

        /// <summary>
        /// 수평 복도 파기
        /// </summary>
        private void CarveHorizontalTunnel(int x1, int x2, int y)
        {
            int minX = Mathf.Min(x1, x2);
            int maxX = Mathf.Max(x1, x2);

            for (int x = minX; x <= maxX; x++)
            {
                if (x >= 0 && x < gridWidth && y >= 0 && y < gridHeight)
                    dungeonGrid[x, y] = TileType.Floor;
            }
        }

        /// <summary>
        /// 수직 복도 파기
        /// </summary>
        private void CarveVerticalTunnel(int x, int y1, int y2)
        {
            int minY = Mathf.Min(y1, y2);
            int maxY = Mathf.Max(y1, y2);

            for (int y = minY; y <= maxY; y++)
            {
                if (x >= 0 && x < gridWidth && y >= 0 && y < gridHeight)
                    dungeonGrid[x, y] = TileType.Floor;
            }
        }

        /// <summary>
        /// 던전 렌더링 (게임오브젝트 생성)
        /// </summary>
        private void RenderDungeon()
        {
            // 기존 타일 제거
            foreach (Transform child in transform)
            {
                Destroy(child.gameObject);
            }

            // 타일 생성
            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    Vector3 tilePos = transform.position + new Vector3(x * tileSize, y * tileSize, 0);

                    if (dungeonGrid[x, y] == TileType.Wall && wallPrefab != null)
                    {
                        GameObject wall = Instantiate(wallPrefab, tilePos, Quaternion.identity, transform);
                        wall.name = $"Wall_{x}_{y}";
                    }
                    else if (dungeonGrid[x, y] == TileType.Floor && floorPrefab != null)
                    {
                        GameObject floor = Instantiate(floorPrefab, tilePos, Quaternion.identity, transform);
                        floor.name = $"Floor_{x}_{y}";
                    }
                }
            }
        }

        /// <summary>
        /// 던전 제거
        /// </summary>
        private void ClearDungeon()
        {
            foreach (Transform child in transform)
            {
                Destroy(child.gameObject);
            }
            rooms.Clear();
        }

        #endregion

        #region Inspector Buttons

        /// <summary>Editor에서 던전 미리보기용 메서드</summary>
        private void OnValidate()
        {
            if (minRoomSize < 2)
                minRoomSize = 2;

            if (maxRoomSize < minRoomSize)
                maxRoomSize = minRoomSize;
        }

        #endregion
    }
}

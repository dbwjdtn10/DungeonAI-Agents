using System.Collections.Generic;
using UnityEngine;

namespace DungeonAI.Navigation
{
    /// <summary>
    /// 그리드 기반 경로 찾기 및 네비게이션 유틸리티
    /// A* 알고리즘, 벽 감지, 시야 확인 포함
    /// </summary>
    public class GridNavigator : MonoBehaviour
    {
        #region Nested Classes

        /// <summary>A* 알고리즘용 그리드 노드</summary>
        private class Node
        {
            public int x, y;
            public float gCost; // 시작점에서의 비용
            public float hCost; // 목표점까지의 휴리스틱 비용
            public Node parent;

            public float FCost => gCost + hCost;

            public Node(int x, int y)
            {
                this.x = x;
                this.y = y;
                this.gCost = 0;
                this.hCost = 0;
                this.parent = null;
            }
        }

        #endregion

        #region Serialized Fields

        [SerializeField] private float gridCellSize = 1f;
        [SerializeField] private int gridWidth = 50;
        [SerializeField] private int gridHeight = 50;
        [SerializeField] private float raycastDistance = 0.5f;
        [SerializeField] private LayerMask wallLayer;

        #endregion

        #region Private Fields

        private Node[,] gridNodes;
        private bool[] walkableGrid;
        private Vector3 gridOrigin;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            InitializeGrid();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 그리드 초기화
        /// </summary>
        public void InitializeGrid()
        {
            gridOrigin = transform.position;
            gridNodes = new Node[gridWidth, gridHeight];
            walkableGrid = new bool[gridWidth * gridHeight];

            // 모든 노드 생성
            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    gridNodes[x, y] = new Node(x, y);
                    walkableGrid[x + y * gridWidth] = true;
                }
            }
        }

        /// <summary>
        /// 위치가 걸을 수 있는지 확인
        /// </summary>
        public bool IsWalkable(Vector3 worldPosition)
        {
            Vector2Int gridPos = WorldToGridPosition(worldPosition);

            if (!IsGridPositionValid(gridPos.x, gridPos.y))
                return false;

            // 레이캐스트로 벽 확인
            if (Physics2D.Raycast(worldPosition, Vector2.zero, raycastDistance, wallLayer))
                return false;

            return walkableGrid[gridPos.x + gridPos.y * gridWidth];
        }

        /// <summary>
        /// 특정 위치를 걸을 수 없게 설정 (벽, 장애물 등)
        /// </summary>
        public void SetUnwalkable(Vector3 worldPosition)
        {
            Vector2Int gridPos = WorldToGridPosition(worldPosition);

            if (IsGridPositionValid(gridPos.x, gridPos.y))
            {
                walkableGrid[gridPos.x + gridPos.y * gridWidth] = false;
            }
        }

        /// <summary>
        /// 특정 위치를 걸을 수 있게 설정
        /// </summary>
        public void SetWalkable(Vector3 worldPosition)
        {
            Vector2Int gridPos = WorldToGridPosition(worldPosition);

            if (IsGridPositionValid(gridPos.x, gridPos.y))
            {
                walkableGrid[gridPos.x + gridPos.y * gridWidth] = true;
            }
        }

        /// <summary>
        /// A* 경로 찾기
        /// </summary>
        /// <param name="startPos">시작 위치</param>
        /// <param name="endPos">목표 위치</param>
        /// <returns>경로 (월드 좌표)</returns>
        public List<Vector3> FindPath(Vector3 startPos, Vector3 endPos)
        {
            Vector2Int startGrid = WorldToGridPosition(startPos);
            Vector2Int endGrid = WorldToGridPosition(endPos);

            List<Vector3> path = new List<Vector3>();

            // 유효성 확인
            if (!IsGridPositionValid(startGrid.x, startGrid.y) ||
                !IsGridPositionValid(endGrid.x, endGrid.y))
            {
                return path;
            }

            // A* 알고리즘
            List<Node> openSet = new List<Node>();
            HashSet<Node> closedSet = new HashSet<Node>();

            Node startNode = gridNodes[startGrid.x, startGrid.y];
            Node endNode = gridNodes[endGrid.x, endGrid.y];

            openSet.Add(startNode);

            while (openSet.Count > 0)
            {
                // 가장 비용이 낮은 노드 찾기
                Node currentNode = openSet[0];
                int currentIndex = 0;

                for (int i = 1; i < openSet.Count; i++)
                {
                    if (openSet[i].FCost < currentNode.FCost)
                    {
                        currentNode = openSet[i];
                        currentIndex = i;
                    }
                }

                openSet.RemoveAt(currentIndex);
                closedSet.Add(currentNode);

                // 목표 도달
                if (currentNode == endNode)
                {
                    // 경로 재구성
                    Node temp = currentNode;
                    while (temp != null)
                    {
                        path.Insert(0, GridToWorldPosition(temp.x, temp.y));
                        temp = temp.parent;
                    }
                    return path;
                }

                // 이웃 노드 확인 (8방향)
                for (int x = -1; x <= 1; x++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        if (x == 0 && y == 0)
                            continue;

                        int newX = currentNode.x + x;
                        int newY = currentNode.y + y;

                        if (!IsGridPositionValid(newX, newY) ||
                            !walkableGrid[newX + newY * gridWidth])
                            continue;

                        Node neighbor = gridNodes[newX, newY];

                        if (closedSet.Contains(neighbor))
                            continue;

                        // 이동 비용 (대각선은 더 비쌈)
                        float moveCost = (x != 0 && y != 0) ? 1.4f : 1f;
                        float newGCost = currentNode.gCost + moveCost;

                        bool isInOpenSet = openSet.Contains(neighbor);

                        if (!isInOpenSet || newGCost < neighbor.gCost)
                        {
                            neighbor.gCost = newGCost;
                            neighbor.hCost = CalculateHeuristic(neighbor, endNode);
                            neighbor.parent = currentNode;

                            if (!isInOpenSet)
                                openSet.Add(neighbor);
                        }
                    }
                }
            }

            // 경로를 찾지 못함
            return path;
        }

        /// <summary>
        /// 직선 시야 확인 (플레이어가 보이는가)
        /// </summary>
        public bool HasLineOfSight(Vector3 fromPos, Vector3 toPos)
        {
            Vector2 direction = (toPos - fromPos).normalized;
            float distance = Vector2.Distance(fromPos, toPos);

            RaycastHit2D hit = Physics2D.Raycast(fromPos, direction, distance, wallLayer);

            return hit.collider == null;
        }

        /// <summary>
        /// 벽 감지 (해당 방향으로 벽이 있는가)
        /// </summary>
        public bool IsWallInDirection(Vector3 position, Vector2 direction)
        {
            RaycastHit2D hit = Physics2D.Raycast(position, direction, raycastDistance, wallLayer);
            return hit.collider != null;
        }

        /// <summary>
        /// 월드 좌표를 그리드 좌표로 변환
        /// </summary>
        public Vector2Int WorldToGridPosition(Vector3 worldPos)
        {
            Vector3 relativePos = worldPos - gridOrigin;
            int gridX = Mathf.RoundToInt(relativePos.x / gridCellSize);
            int gridY = Mathf.RoundToInt(relativePos.y / gridCellSize);
            return new Vector2Int(gridX, gridY);
        }

        /// <summary>
        /// 그리드 좌표를 월드 좌표로 변환
        /// </summary>
        public Vector3 GridToWorldPosition(int gridX, int gridY)
        {
            return gridOrigin + new Vector3(gridX * gridCellSize, gridY * gridCellSize, 0);
        }

        /// <summary>
        /// 그리드 위치 유효성 확인
        /// </summary>
        public bool IsGridPositionValid(int x, int y)
        {
            return x >= 0 && x < gridWidth && y >= 0 && y < gridHeight;
        }

        /// <summary>
        /// 두 위치 사이의 거리 (그리드 기준)
        /// </summary>
        public float GetGridDistance(Vector3 posA, Vector3 posB)
        {
            Vector2Int gridA = WorldToGridPosition(posA);
            Vector2Int gridB = WorldToGridPosition(posB);
            return Vector2Int.Distance(gridA, gridB);
        }

        /// <summary>
        /// 위치가 근처 적과 충돌할 것 같은지 예측
        /// </summary>
        public bool WillCollideWithWalls(Vector3 currentPos, Vector3 nextPos)
        {
            // 선형 보간으로 중간 지점들 확인
            int steps = Mathf.CeilToInt(Vector3.Distance(currentPos, nextPos) / gridCellSize);

            for (int i = 0; i <= steps; i++)
            {
                float t = steps > 0 ? i / (float)steps : 0;
                Vector3 checkPos = Vector3.Lerp(currentPos, nextPos, t);

                if (!IsWalkable(checkPos))
                    return true;
            }

            return false;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// A* 휴리스틱 계산 (맨해튼 거리)
        /// </summary>
        private float CalculateHeuristic(Node from, Node to)
        {
            int dX = Mathf.Abs(from.x - to.x);
            int dY = Mathf.Abs(from.y - to.y);
            return dX + dY;
        }

        #endregion

        #region Debug Methods

        /// <summary>
        /// 그리드 시각화 (Gizmo)
        /// </summary>
        private void OnDrawGizmos()
        {
            if (!enabled)
                return;

            Gizmos.color = Color.green;
            Vector3 origin = transform.position;

            // 그리드 선 그리기
            for (int x = 0; x <= gridWidth; x++)
            {
                Vector3 startPos = origin + new Vector3(x * gridCellSize, 0, 0);
                Vector3 endPos = origin + new Vector3(x * gridCellSize, gridHeight * gridCellSize, 0);
                Gizmos.DrawLine(startPos, endPos);
            }

            for (int y = 0; y <= gridHeight; y++)
            {
                Vector3 startPos = origin + new Vector3(0, y * gridCellSize, 0);
                Vector3 endPos = origin + new Vector3(gridWidth * gridCellSize, y * gridCellSize, 0);
                Gizmos.DrawLine(startPos, endPos);
            }
        }

        #endregion
    }
}

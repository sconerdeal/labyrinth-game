using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class LabyrinthBuilder : MonoBehaviour
{

    GameObject pathOriginalBlock;
    enum CellPath
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3,
        Visited = 4
    }


    Stack<Point> mystackXY;


    static int mazeWidth = 40;
    static int mazeHeight = 40;
    static int pathWidth = 10; // 8
    static int spacingBetweenBlocks = 4; // space between path
    static float mazeZcoord = 25f; // how tall the maze is (25f)
    static float middleEmptySpaceBlocksFraction = 0.05f; // how many empty space blocks should be kept in the middle - fraction of the all blocks number
    static int pathLengthFromSpawnToMiddle = 40; // how far away from middle entrance is each spawn located
    static int numberOfTeams = 4;


    // some calculating some numbers with constants
    static Point middleBlockCoords;
    static int numberOfMiddleBlocks = (int)(middleEmptySpaceBlocksFraction * (mazeWidth * mazeHeight));
    // Getting boundaries for middle blocks that will be skipped
    static int middleRectangleSideLengthX = (int)Math.Sqrt(numberOfMiddleBlocks * mazeWidth / mazeHeight);
    static int middleRectangleSideLengthY = (int)Math.Sqrt(numberOfMiddleBlocks * mazeHeight / mazeWidth);

    static int spaceBetweenCenters = pathWidth + spacingBetweenBlocks + spacingBetweenBlocks;
    //

    static int[][] maze;

    static int visitedCells = 1;

    Point[,] pathToSpawnPoint;




    static float startCoordX = 1000f;
    static float startCoordZ = 700f;

    GameObject[,,] blocksArr;

    GameObject[,,] pathBlocks;

    GameObject[,] spawnBlocks;


    // making first coords
    static Point firstCoords;


    public void CreateMaze() // 
    {
        print("creating a maze");


        CreateObjectInstances();
        CreateInitialMazeBlocks(); // creates all of the initial maze blocks
        CreateMazeStack(); // creates maze stack and adds values to maze[][] array
        CreateMazePaths(); // connects maze elements and creates the path
        CreatePathsObjectsFromSpawnPoints(); // creating spawnpoint path objects
    }
    public void CreateObjectInstances()
    {
        pathOriginalBlock = (GameObject)AssetDatabase.LoadAssetAtPath("Assets/Prefabs/OriginalBlock.prefab", typeof(GameObject));
        blocksArr = new GameObject[mazeWidth, mazeHeight, 4]; // array for all block objects
        pathBlocks = new GameObject[mazeWidth * mazeHeight, 2, 2]; // array for all path objects [..total number of blocks.., 0-SOUTH 1-EAST, 2 blocks for each side
        spawnBlocks = new GameObject[numberOfTeams, pathLengthFromSpawnToMiddle];

        pathToSpawnPoint = new Point[numberOfTeams, pathLengthFromSpawnToMiddle]; // saving paths to spawnpoints from the middle
        firstCoords = new Point(0, 0);
        middleBlockCoords = new Point(mazeWidth / 2, mazeHeight / 2);
        mystackXY = new Stack<Point>();

        maze = new int[mazeWidth * mazeHeight][];
    }
    public void CreateInitialMazeBlocks()
    {
        mystackXY.Push(firstCoords);

        // initializing array
        for (int i = 0; i < maze.Length; i++)
        {
            maze[i] = new int[Enum.GetNames(typeof(CellPath)).Length];
            for (int j = 0; j < 5; j++)
            {
                maze[i][j] = 0;
            }

        }
        maze[0][(int)CellPath.Visited] = 1;
        maze[0][(int)CellPath.East] = 1;
        maze[0][(int)CellPath.North] = 1;




        // drawing out a maze

        for (int x = 0; x < mazeWidth; x++)
        {
            for (int y = 0; y < mazeHeight; y++)
            {
                // skipping middle blocks
                if ((middleBlockCoords.X - (middleRectangleSideLengthX / 2) <= x && x <= middleBlockCoords.X + (middleRectangleSideLengthX / 2)) && (middleBlockCoords.Y - (middleRectangleSideLengthY / 2) <= y && y <= middleBlockCoords.Y + (middleRectangleSideLengthY / 2))) continue;

                // drawing out walls for 0- NORTH, 1- EAST, 2-SOUTH, 3-WEST
                blocksArr[x, y, (int)CellPath.North] = Instantiate(pathOriginalBlock, new Vector3(startCoordX + x * spaceBetweenCenters, mazeZcoord / 2f, startCoordZ + y * spaceBetweenCenters + (pathWidth + spacingBetweenBlocks) * 0.5f), Quaternion.identity);
                blocksArr[x, y, (int)CellPath.East] = Instantiate(pathOriginalBlock, new Vector3(startCoordX + x * spaceBetweenCenters + (pathWidth + spacingBetweenBlocks) * 0.5f, mazeZcoord / 2f, startCoordZ + y * spaceBetweenCenters), Quaternion.identity);
                blocksArr[x, y, (int)CellPath.South] = Instantiate(pathOriginalBlock, new Vector3(startCoordX + x * spaceBetweenCenters, mazeZcoord / 2f, startCoordZ + y * spaceBetweenCenters - (pathWidth + spacingBetweenBlocks) * 0.5f), Quaternion.identity);
                blocksArr[x, y, (int)CellPath.West] = Instantiate(pathOriginalBlock, new Vector3(startCoordX + x * spaceBetweenCenters - (pathWidth + spacingBetweenBlocks) * 0.5f, mazeZcoord / 2f, startCoordZ + y * spaceBetweenCenters), Quaternion.identity);

                // Scaling up the walls
                blocksArr[x, y, (int)CellPath.North].transform.localScale = new Vector3(pathWidth + 2 * spacingBetweenBlocks, mazeZcoord, spacingBetweenBlocks);
                blocksArr[x, y, (int)CellPath.South].transform.localScale = new Vector3(pathWidth + 2 * spacingBetweenBlocks, mazeZcoord, spacingBetweenBlocks);
                blocksArr[x, y, (int)CellPath.East].transform.localScale = new Vector3(spacingBetweenBlocks, mazeZcoord, pathWidth);
                blocksArr[x, y, (int)CellPath.West].transform.localScale = new Vector3(spacingBetweenBlocks, mazeZcoord, pathWidth);
            }
        }
    }
    public int offsetIndex(int x, int y)
    {
        int index;
        Point p = mystackXY.Peek();
        p.Offset(x, y);
        index = (p.Y * mazeWidth) + p.X;

        //print("offsetIndex returned: " + index);

        return index;
    }

    public void CreateMazeStack()
    {
        // ACTUAL MAZE CREATION PART
        while (visitedCells < ((mazeWidth * mazeHeight) - numberOfMiddleBlocks) - 1)
        {
            // Step 1 create a set of unvisited neighbours
            List<int> neighbours = new List<int>();


            // SOUTH neighbour
            if (mystackXY.Peek().Y > 0 && maze[offsetIndex(0, -1)][(int)CellPath.Visited] == 0 && CheckIfNeighbourIsNotInMiddle(0, -1))
            {
                neighbours.Add(0); // 0 means that it has southern neighbour
            }
            // EAST neighbour
            if (mystackXY.Peek().X < mazeWidth - 1 && maze[offsetIndex(1, 0)][(int)CellPath.Visited] == 0 && CheckIfNeighbourIsNotInMiddle(1, 0))
            {
                neighbours.Add(1);
            }
            // NORTH neighbor
            if (mystackXY.Peek().Y < mazeHeight - 1 && maze[offsetIndex(0, 1)][(int)CellPath.Visited] == 0 && CheckIfNeighbourIsNotInMiddle(0, 1))
            {
                neighbours.Add(2); // 2 means that it has northern neighbour
            }
            // WEST neighbour
            if (mystackXY.Peek().X > 0 && maze[offsetIndex(-1, 0)][(int)CellPath.Visited] == 0 && CheckIfNeighbourIsNotInMiddle(-1, 0))
            {
                neighbours.Add(3);
            }


            // Are there any neighbours available?
            if (neighbours.Any())
            {
                //print("neighbours found");
                // Choose one available neighbour at random
                int randomIndex = UnityEngine.Random.Range(0, neighbours.Count);
                int next_cell_dir = neighbours[randomIndex];

                // Create a path between the neighbour and the current cell
                switch (next_cell_dir)
                {
                    case 0: // SOUTH
                        maze[offsetIndex(0, 0)][(int)CellPath.South] = 1;
                        maze[offsetIndex(0, -1)][(int)CellPath.North] = 1;
                        maze[offsetIndex(0, -1)][(int)CellPath.Visited] = 1;
                        mystackXY.Push(new Point(mystackXY.Peek().X, mystackXY.Peek().Y - 1));
                        break;

                    case 1: // East
                        maze[offsetIndex(0, 0)][(int)CellPath.East] = 1;
                        maze[offsetIndex(1, 0)][(int)CellPath.West] = 1;
                        maze[offsetIndex(1, 0)][(int)CellPath.Visited] = 1;
                        mystackXY.Push(new Point(mystackXY.Peek().X + 1, mystackXY.Peek().Y));

                        break;

                    case 2: // North
                        maze[offsetIndex(0, 0)][(int)CellPath.North] = 1;
                        maze[offsetIndex(0, 1)][(int)CellPath.South] = 1;
                        maze[offsetIndex(0, 1)][(int)CellPath.Visited] = 1;
                        mystackXY.Push(new Point(mystackXY.Peek().X, mystackXY.Peek().Y + 1));
                        break;

                    case 3: // West
                        maze[offsetIndex(0, 0)][(int)CellPath.West] = 1;
                        maze[offsetIndex(-1, 0)][(int)CellPath.East] = 1;
                        maze[offsetIndex(-1, 0)][(int)CellPath.Visited] = 1;
                        mystackXY.Push(new Point(mystackXY.Peek().X - 1, mystackXY.Peek().Y));
                        break;


                }

                visitedCells++;
            }
            else
            {
                // No available neighbours so backtrack!
                //print("No available neighbours. popping stack with size:");
                //print(mystackXY.Count);
                mystackXY.Pop();
                //if(mystackXY.Count > 1) mystackXY.Pop();
            }
            CreateSpawnPaths(); // creating paths from middle to spawnpoints
        }
        // Adding pathways to the middle
        AddPathwaysToMiddle();

    }
    public void CreateMazePaths()
    {
        // CHECK IF THERE'S A PATH AND THEN CREATE ONE

        for (int x = 0; x < mazeWidth; x++) // for (int x = 0; x < mazeWidth; x++)
        {
            for (int y = 0; y < mazeHeight; y++) // for (int y = 0; y < mazeHeight; y++)
            {
                if (maze[(y * mazeWidth) + x][(int)CellPath.North] == 1) // has a path to the NORTH /// && !pathBlocks[(y * mazeWidth) + x, 0, p, s]
                {
                    // DESTROYING BLOCKS TO THE NORTH and SOUTH
                    Destroy(blocksArr[x, y, (int)CellPath.North]);
                    Destroy(blocksArr[x, y + 1, (int)CellPath.South]);


                    // creating for both sides walls
                    pathBlocks[(y * mazeWidth) + x, 0, 0] = Instantiate(pathOriginalBlock, new Vector3(startCoordX + x * spaceBetweenCenters - ((pathWidth + spacingBetweenBlocks) * 0.5f), mazeZcoord / 2f, startCoordZ + y * spaceBetweenCenters + 0.5f * pathWidth + spacingBetweenBlocks), Quaternion.identity);
                    pathBlocks[(y * mazeWidth) + x, 0, 1] = Instantiate(pathOriginalBlock, new Vector3(startCoordX + x * spaceBetweenCenters + ((pathWidth + spacingBetweenBlocks) * 0.5f), mazeZcoord / 2f, startCoordZ + y * spaceBetweenCenters + 0.5f * pathWidth + spacingBetweenBlocks), Quaternion.identity);

                    //scaling them up
                    pathBlocks[(y * mazeWidth) + x, 0, 0].transform.localScale = new Vector3(spacingBetweenBlocks, mazeZcoord, 2 * spacingBetweenBlocks);
                    pathBlocks[(y * mazeWidth) + x, 0, 1].transform.localScale = new Vector3(spacingBetweenBlocks, mazeZcoord, 2 * spacingBetweenBlocks);

                }
                if (maze[(y * mazeWidth) + x][(int)CellPath.East] == 1) // has a path to the EAST
                {
                    // DESTROYING BLOCKS TO THE EAST AND WEST
                    Destroy(blocksArr[x, y, (int)CellPath.East]);
                    Destroy(blocksArr[x + 1, y, (int)CellPath.West]);


                    // creating for both sides walls
                    pathBlocks[(y * mazeWidth) + x, 1, 0] = Instantiate(pathOriginalBlock, new Vector3(startCoordX + x * spaceBetweenCenters + 0.5f * pathWidth + spacingBetweenBlocks, mazeZcoord / 2f, startCoordZ + y * spaceBetweenCenters - (pathWidth + spacingBetweenBlocks) * 0.5f), Quaternion.identity);
                    pathBlocks[(y * mazeWidth) + x, 1, 1] = Instantiate(pathOriginalBlock, new Vector3(startCoordX + x * spaceBetweenCenters + 0.5f * pathWidth + spacingBetweenBlocks, mazeZcoord / 2f, startCoordZ + y * spaceBetweenCenters + (pathWidth + spacingBetweenBlocks) * 0.5f), Quaternion.identity);

                    //scaling them up
                    pathBlocks[(y * mazeWidth) + x, 1, 0].transform.localScale = new Vector3(2 * spacingBetweenBlocks, mazeZcoord, spacingBetweenBlocks);
                    pathBlocks[(y * mazeWidth) + x, 1, 1].transform.localScale = new Vector3(2 * spacingBetweenBlocks, mazeZcoord, spacingBetweenBlocks);

                    //pathBlocks[(y * mazeWidth) + x, 1, p, s] = Instantiate(pathOriginalBlock, new Vector3(startCoordX + (x * (spacingBetweenBlocks + pathWidth)) + pathWidth + s, 0f, startCoordZ + (y * (spacingBetweenBlocks + pathWidth)) + p), Quaternion.identity);
                    //print("adding path to the EAST with cords: " + (startCoordX + x * (pathWidth + spacingBetweenBlocks) + s) + ", 0f, " +(startCoordZ + y * (pathWidth + 1) + p));
                }


            }
        }

    }
    public void AddPathwaysToMiddle()
    {

        // Only North and East because maze algorithm only creates path in these directions
        maze[((middleBlockCoords.Y - 1 - middleRectangleSideLengthY / 2) * mazeWidth) + middleBlockCoords.X][(int)CellPath.North] = 1;
        maze[((middleBlockCoords.Y + middleRectangleSideLengthY / 2) * mazeWidth) + middleBlockCoords.X][(int)CellPath.North] = 1; // 
        maze[(middleBlockCoords.Y * mazeWidth) + middleBlockCoords.X - 1 - middleRectangleSideLengthX / 2][(int)CellPath.East] = 1;
        maze[(middleBlockCoords.Y * mazeWidth) + middleBlockCoords.X + middleRectangleSideLengthX / 2][(int)CellPath.East] = 1; // 
    }
    public bool CheckIfNeighbourIsNotInMiddle(int x, int y)
    {
        Point p = mystackXY.Peek();
        p.Offset(x, y);
        if ((middleBlockCoords.X - (middleRectangleSideLengthX / 2) <= p.X && p.X <= middleBlockCoords.X + (middleRectangleSideLengthX / 2)) && (middleBlockCoords.Y - (middleRectangleSideLengthY / 2) <= p.Y && p.Y <= middleBlockCoords.Y + (middleRectangleSideLengthY / 2)))
        {

            return false;
        }
        else
        {
            //print("returned true");
            return true; // not in the middle
        }
    }
    public void CreateSpawnPaths() // Creates an array of paths for each of the entrances
    {

        Point p = mystackXY.Peek();
        // south path
        if (p.X == middleBlockCoords.X && p.Y == middleBlockCoords.Y - 1 - middleRectangleSideLengthY / 2)
        {
            var spawnpointsStackXY = new Stack<Point>(new Stack<Point>(mystackXY)); // cloning the stack
            for (int i = 0; i < pathLengthFromSpawnToMiddle; i++)
            {
                pathToSpawnPoint[(int)CellPath.South, i] = spawnpointsStackXY.Peek();
                spawnpointsStackXY.Pop();
            }

        }
        // North path
        if (p.X == middleBlockCoords.X && p.Y == middleBlockCoords.Y + 1 + middleRectangleSideLengthY / 2)
        {
            var spawnpointsStackXY = new Stack<Point>(new Stack<Point>(mystackXY)); // cloning the stack
            for (int i = 0; i < pathLengthFromSpawnToMiddle; i++)
            {
                pathToSpawnPoint[(int)CellPath.North, i] = spawnpointsStackXY.Peek();
                spawnpointsStackXY.Pop();
            }

        }
        // West path
        if (p.X == middleBlockCoords.X - 1 - middleRectangleSideLengthX / 2 && p.Y == middleBlockCoords.Y)
        {
            var spawnpointsStackXY = new Stack<Point>(new Stack<Point>(mystackXY)); // cloning the stack
            for (int i = 0; i < pathLengthFromSpawnToMiddle; i++)
            {
                pathToSpawnPoint[(int)CellPath.West, i] = spawnpointsStackXY.Peek();
                spawnpointsStackXY.Pop();
            }
        }
        // East path
        if (p.X == middleBlockCoords.X + 1 + middleRectangleSideLengthX / 2 && p.Y == middleBlockCoords.Y)
        {
            var spawnpointsStackXY = new Stack<Point>(new Stack<Point>(mystackXY)); // cloning the stack
            for (int i = 0; i < pathLengthFromSpawnToMiddle; i++)
            {
                pathToSpawnPoint[(int)CellPath.East, i] = spawnpointsStackXY.Peek();
                spawnpointsStackXY.Pop();
            }

        }

    }

    public void CreatePathsObjectsFromSpawnPoints()
    {

        for(int j=0; j < numberOfTeams; j++) // j for each direction NORTH=0, EAST=1, SOUTH=2, WEST=3
        {
            for (int i = 0; i < pathLengthFromSpawnToMiddle; i++) // i for each block
            {
                Point p = pathToSpawnPoint[j, i];

                spawnBlocks[j, i] = Instantiate(pathOriginalBlock, new Vector3(startCoordX + p.X * spaceBetweenCenters, mazeZcoord+j, startCoordZ + p.Y * spaceBetweenCenters), Quaternion.identity);

                if (i == pathLengthFromSpawnToMiddle - 1) // making the final block bigger
                {
                    spawnBlocks[j, i].transform.localScale = new Vector3(pathWidth/2, mazeZcoord, pathWidth/2);
                }
                else
                {
                    spawnBlocks[j, i].transform.localScale = new Vector3(pathWidth/2, mazeZcoord / 40f, pathWidth/2);
                }
                

                UnityEngine.Color color = UnityEngine.Color.red;
                color.g = 0.25f * (j+1);
                spawnBlocks[j, i].GetComponent<Renderer>().material.color = color;
            }
        }
    }
}



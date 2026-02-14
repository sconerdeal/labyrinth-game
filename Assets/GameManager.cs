using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        //LabyrinthBuilder Maze = new LabyrinthBuilder();
        //Maze.CreateMaze();
        
        
        LabyrinthBuilder Maze = gameObject.AddComponent<LabyrinthBuilder>();
        Maze.CreateMaze();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

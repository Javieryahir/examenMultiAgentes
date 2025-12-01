using System;
using System.Collections.Generic;
using UnityEngine;
using NativeWebSocket;


[Serializable]
public class WalkerData
{
    public int id;
    public int type;
    public int x;
    public int y;
    public int collected;
}

[Serializable]
public class StatePacket
{
    public int[] board;
    public List<WalkerData> walkers;
    public int cycle;
}

public class SimulationController : MonoBehaviour
{
    public GameObject tilePrefab;
    public GameObject walkerPrefab;

    private WebSocket socket;

    private GameObject[,] boardTiles = new GameObject[8, 8];
    private Dictionary<int, GameObject> walkerObjects = new Dictionary<int, GameObject>();
    private Dictionary<string, GameObject> itemObjects = new Dictionary<string, GameObject>();

    private readonly Color groundColor = new Color(0.59f, 0.29f, 0.0f);
    private readonly Color colorTypeA = Color.red;
    private readonly Color colorTypeB = Color.blue;
    private readonly Color colorTypeC = Color.green;
    private readonly Color itemColor = Color.yellow;

    private int walker1_collected = 0;
    private int walker2_collected = 0;
    private int walker3_collected = 0;
    private int currentCycle = 0;

    async void Start()
    {
        InitializeBoard();

        socket = new WebSocket("ws://localhost:8765");

        socket.OnMessage += (bytes) =>
        {
            string json = System.Text.Encoding.UTF8.GetString(bytes);
            Debug.Log(json);
            StatePacket packet = JsonUtility.FromJson<StatePacket>(json);

            RefreshBoardTiles(packet.board);
            RefreshWalkers(packet.walkers);
            RefreshCounters(packet.walkers);
            currentCycle = packet.cycle;
        };

        await socket.Connect();
    }

    private void InitializeBoard()
    {
        float spacing = 1.1f;

        for (int i = 0; i < 8; i++)
        {
            for (int j = 0; j < 8; j++)
            {
                GameObject tile = Instantiate(tilePrefab);
                tile.transform.position = new Vector3(i * spacing, 0, j * spacing);
                tile.GetComponent<Renderer>().material.color = groundColor;

                boardTiles[i, j] = tile;
            }
        }
    }

    private void RefreshBoardTiles(int[] boardState)
    {
        for (int i = 0; i < 8; i++)
        {
            for (int j = 0; j < 8; j++)
            {
                int index = i * 8 + j;
                int value = boardState[index];

                Color tileColor = groundColor;
                if (value == 1) tileColor = colorTypeA;
                if (value == 2) tileColor = colorTypeB;
                if (value == 3) tileColor = colorTypeC;
                if (value == 4) tileColor = itemColor;

                boardTiles[i, j].GetComponent<Renderer>().material.color = tileColor;
            }
        }
    }

    private void RefreshWalkers(List<WalkerData> walkerList)
    {
        foreach (var walker in walkerList)
        {
            if (!walkerObjects.ContainsKey(walker.id))
            {
                GameObject walkerObj = Instantiate(walkerPrefab);
                walkerObjects[walker.id] = walkerObj;


                if (walker.type == 1) walkerObj.GetComponent<Renderer>().material.color = colorTypeA;
                if (walker.type == 2) walkerObj.GetComponent<Renderer>().material.color = colorTypeB;
                if (walker.type == 3) walkerObj.GetComponent<Renderer>().material.color = colorTypeC;
            }

            GameObject obj = walkerObjects[walker.id];
            obj.transform.position = new Vector3(walker.x * 1.1f, 0.5f, walker.y * 1.1f);
        }
    }

    private void RefreshCounters(List<WalkerData> walkerList)
    {
        foreach (var walker in walkerList)
        {
            if (walker.id == 1) walker1_collected = walker.collected;
            if (walker.id == 2) walker2_collected = walker.collected;
            if (walker.id == 3) walker3_collected = walker.collected;
        }
    }

    private void Update()
    {
        socket.DispatchMessageQueue();
    }

    private void OnGUI()
    {
        GUI.skin.label.fontSize = 18;
        GUI.color = colorTypeA;
        GUI.Label(new Rect(10, 10, 300, 30), $"Walker 1 (Rojo) - Recolectados: {walker1_collected}");
        
        GUI.color = colorTypeB;
        GUI.Label(new Rect(10, 45, 300, 30), $"Walker 2 (Azul) - Recolectados: {walker2_collected}");
        
        GUI.color = colorTypeC;
        GUI.Label(new Rect(10, 80, 300, 30), $"Walker 3 (Verde) - Recolectados: {walker3_collected}");
        
        GUI.color = Color.white;
        GUI.Label(new Rect(10, 115, 300, 30), $"Ciclo: {currentCycle}");
        
        GUI.Label(new Rect(10, 150, 300, 30), "Amarillo = Objetos");
    }

    private async void OnApplicationQuit()
    {
        await socket.Close();
    }
}

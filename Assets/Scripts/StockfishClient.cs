using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;

public class StockfishClient : MonoBehaviour
{
    private Process stockfish;
    private readonly List<string> moves = new();

    public void StartEngine()
    {
        string exePath = Path.Combine(
            Application.streamingAssetsPath,
            "Stockfish",
            "stockfish-windows-x86-64-avx2.exe"
        );

        if (!File.Exists(exePath))
        {
            UnityEngine.Debug.LogError("[StockfishClient] Stockfish executable not found at: " + exePath);
            return;
        }

        stockfish = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            }
        };

        stockfish.Start();

        Send("uci");
        Send("isready");
        Send("setoption name Skill Level value 2");
        Send("ucinewgame");
        
        UnityEngine.Debug.Log("[StockfishClient] Engine started successfully.");
    }

    public async System.Threading.Tasks.Task<string> GetBestMoveAsync(string fen)
    {
        if (stockfish == null || stockfish.HasExited)
        {
            UnityEngine.Debug.LogError("[StockfishClient] Engine is not running!");
            return null;
        }

        Send("position fen " + fen);
        Send("go movetime 500");

        string line;
        while ((line = await stockfish.StandardOutput.ReadLineAsync()) != null)
        {
            if (line.StartsWith("bestmove"))
            {
                return line.Split(' ')[1];
            }
        }

        return null;
    }

    private void Send(string command)
    {
        if (stockfish == null || stockfish.HasExited) return;
        
        stockfish.StandardInput.WriteLine(command);
        stockfish.StandardInput.Flush();
    }

    private void OnApplicationQuit()
    {
        if (stockfish != null && !stockfish.HasExited)
        {
            Send("quit");
            stockfish.Kill();
            stockfish.Dispose();
        }
    }
}

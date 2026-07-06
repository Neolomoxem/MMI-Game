# MMI-Game (3D Chess vs. Stockfish)

A fully functional 3D Chess game built in Unity, featuring strict rule enforcement via `ChessDotNet`, drag-and-drop gameplay, and a fully integrated Stockfish AI opponent.

## Prerequisites
- **Unity:** Version `6000.4.2f1` (or newer)
- **Git LFS:** The repository uses Git Large File Storage (LFS) to store the underlying Stockfish executable. Ensure you have [Git LFS installed](https://git-lfs.github.com/) before cloning.

## Setup Instructions

1. **Clone the Repository:**
   ```bash
   git lfs install
   git clone https://github.com/Neolomoxem/MMI-Game.git
   ```

2. **Open the Project:**
   Open **Unity Hub**, click on `Add -> Add project from disk`, and select the cloned `MMI-Game` folder. Open the project.

3. **Generate the Scene:**
   To set up the board, pieces, and cameras:
   - In the top menu bar of the Unity Editor, click on **Tools** > **Generate Chess Scene**. 
   - This will instantly spawn the environment, the 3D board, the colored primitive pieces, and automatically attach the interaction scripts.

4. **Play the Game:**
   - Press the **Play** button at the top center of the Unity Editor.
   - You play as White. Click and drag your pieces to make a move.
   - If a pawn reaches the opposite end of the board, a radial menu will appear letting you choose a piece to promote to.
   - The Stockfish AI controls the Black pieces and will automatically respond to your moves.
   - An overlay UI will inform you of the current turn order and alert you of Checks and Checkmates!

## Project Architecture
- `ChessInteractionManager.cs`: The core gameplay loop handling mouse input, drag-and-drop piece snapping, and coordinating with the internal chess logic.
- `StockfishClient.cs`: Handles background processes to boot up the `stockfish-windows-x86-64-avx2.exe` binary and requests engine moves asynchronously.
- `ChessSceneGenerator.cs`: Editor script to quickly scaffold and reset the 3D game scene without having to manually place objects.
- `ChessDotNet`: Embedded package used as the strict logical arbiter. Handles legal move validation, FEN string generation, castling, and en passant logic.

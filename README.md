# 🧟 Zombie Survival FPS

A **single-player, first-person zombie survival shooter** built in **Unity 2020.3 (LTS)**. The game emphasizes **progressive danger**, **resource scarcity**, and **systemic survival pressure** rather than arcade-style wave defense.

For detailed project documentation, see [`Assets/docs.md`](Assets/docs.md).

---

## 🚀 Getting Started (For Beginners)

### Prerequisites

- **Unity Hub** installed ([Download here](https://unity.com/download))
- **Unity 2020.3.24f1 (LTS)** - Install via Unity Hub
- **Git** installed ([Download here](https://git-scm.com/downloads))

### Step 1: Clone the Repository

1. Open **Git Bash** (Windows) or **Terminal** (Mac/Linux)
2. Navigate to where you want the project:
   ```bash
   cd "C:\Your\Projects\Folder"
   ```
3. Clone the repository:
   ```bash
   git clone https://github.com/noclipping/UnityZProject.git
   ```
4. Navigate into the project folder:
   ```bash
   cd UnityZProject
   ```

### Step 2: Open in Unity

1. Open **Unity Hub**
2. Click **"Open"** or **"Add"** button
3. Navigate to the cloned `UnityZProject` folder
4. Select the folder and click **"Open"**
5. Unity will automatically:
   - Detect the Unity version (2020.3.24f1)
   - Install packages from `Packages/manifest.json` (like `npm install` in web dev)
   - Generate necessary files

**Note:** First time opening may take a few minutes as Unity sets up the project.

### Step 3: Install Required Asset Packs

The following third-party asset packs are required but not included in the repository (they're too large for Git):

1. **Low Poly Shooter Pack - Free Sample** (Infima Games)
   - Download from Unity Asset Store
   - Import into the project

2. **Modular First Person Controller**
   - Download from Unity Asset Store
   - Import into the project

3. **Tactical Knife - Silent Hunter**
   - Download from Unity Asset Store
   - Import into the project

**How to import:**
- Open Unity Asset Store in Unity (Window → Asset Store)
- Search for each asset pack
- Click **"Download"** then **"Import"**
- Import all assets when prompted

### Step 4: Open the Game Scene

1. In Unity, go to **File → Open Scene**
2. Navigate to `Assets/GameplayScene.unity`
3. Click **"Open"**
4. Press **Play** button (▶) to test the game

---

## 📋 Quick Reference

- **Main Menu Scene**: `Assets/MainMenuScene.unity`
- **Gameplay Scene**: `Assets/GameplayScene.unity`
- **Scripts**: `Assets/Scripts/`
- **Documentation**: `Assets/docs.md`

---

## 🛠️ Troubleshooting

**Unity version mismatch?**
- Install Unity 2020.3.24f1 via Unity Hub
- Unity will prompt you to install if missing

**Missing packages?**
- Unity should auto-install from `Packages/manifest.json`
- If not, go to **Window → Package Manager** and click **"Refresh"**

**Missing asset packs?**
- Make sure you've imported all three asset packs listed above
- Check that folders exist in `Assets/`:
  - `Assets/Infima Games/`
  - `Assets/ModularFirstPersonController/`
  - `Assets/TacticalKnife_SilentHunter/`

**Scripts not compiling?**
- Wait for Unity to finish importing assets
- Check **Console** window for errors (Window → General → Console)

---

## 📚 More Information

For detailed project documentation, architecture, and system descriptions, see [`Assets/docs.md`](Assets/docs.md).

---

## 📝 License

[Add your license here]

# Air Hockey RL (Unity)

Air Hockey project with agents trained using Unity ML-Agents.

<img src="https://github.com/user-attachments/assets/ddf7415c-efd2-48dd-ba6e-c186e3ebf64b" width="800" alt="Air Hockey screenshot" />


## Requirements / Packages

- Unity (2022)
- Unity Recorder (com.unity.recorder)
  - Install: Window → Package Manager → Unity Registry → "Recorder" → Install
- ML-Agents (com.unity.ml-agents)
  - Install: Window → Package Manager → Unity Registry → "ML Agents" → Install
  - (Optional for training) Python package: `pip install mlagents`

## How to run

1. Download AirHockeyPackage.unitypackage
2. Load the main Air Hockey scene.
3. Press Play.


## Training (summary)

- Agents were trained with Unity ML-Agents.
- Example command: `mlagents-learn <your_config>.yaml --run-id=<id> --time-scale=20` and then press Play in the Editor.
- You can tweak rewards and resets in the `AirHockeyEnvController` script.

## Credits

- Models and agent training by Tito Botelho.

## License

Open and permissive: you may use, modify, and distribute this project freely, including for commercial purposes. Attribution to the author (Tito Botelho) is appreciated.


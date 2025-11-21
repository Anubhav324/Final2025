Got it — your **2D and 3D arms move based on a target position**, not keyboard input.
Here is the **updated GitHub-ready README.md** with correct logic.

---

# Unity Robotic Arm Control

A Unity project containing:

* **Servo motor rotation** using arrow keys
* **2D robotic arm** that moves toward a **target point**
* **3D robotic arm** that moves toward a **target object**

This repository is ideal for learning forward kinematics, target-based joint rotation, and robotic motion inside Unity.

---

## 🚀 Features

### 🔧 **1. Servo Motor Control**

* Servo rotates using **Up & Down Arrow Keys**.
* Simple, clean Unity C# implementation.
* Perfect for basic actuator simulation.

### 🦾 **2. 2D Robotic Arm (Target-Based)**

* The arm rotates its joints to follow a **2D target point**.
* Smooth pointing/aiming mechanics.
* Useful for understanding robotic kinematics in 2D.

### 🦿 **3. 3D Robotic Arm (Target-Based)**

* A 3D articulated arm that orients itself toward a **target Transform**.
* Rotates multiple joints depending on target position.
* Great for robotics, simulations, and Unity animation setup.

---

## 📁 Project Structure

```
/Assets
  /ServoControl
    - ServoControl.cs
    - Scenes

  /Arm2D
    - Arm2DController.cs
    - Target2D.cs
    - Scenes

  /Arm3D
    - Arm3DController.cs
    - Target3D.cs
    - Models
    - Scenes
```

---

## 🕹️ Controls

| System      | Action                    | Input                                              |
| ----------- | ------------------------- | -------------------------------------------------- |
| Servo Motor | Rotate Up                 | ⬆️ Up Arrow                                        |
| Servo Motor | Rotate Down               | ⬇️ Down Arrow                                      |
| 2D Arm      | Moves towards a 2D target | Click or drag target (depends on your scene setup) |
| 3D Arm      | Moves towards a 3D target | Move target object in scene                        |

---

## 🎯 Target-Based Movement

Both arms rotate joints automatically based on the **target position**:

### 2D Arm

* Computes angle using:

  ```
  Mathf.Atan2(target.y - joint.y, target.x - joint.x)
  ```
* Rotates each segment to face the target point.

### 3D Arm

* Uses Unity `LookAt()` or custom joint rotation logic to point toward the target.
* Supports multiple joints acting together.

---

## 🛠 Requirements

* **Unity 2021+**
* C# enabled
* Works on Windows/Mac/Linux

---

## ▶️ How to Run

1. Clone/download the repo

   ```bash
   git clone https://github.com/<username>/<repo-name>
   ```
2. Open the project in Unity.
3. Choose any of these scenes:

   * `ServoControlScene`
   * `Arm2D_TargetScene`
   * `Arm3D_TargetScene`
4. Hit **Play**, move the target, and see the arm follow it.

---




## 🤝 Contributing

Pull requests are welcome!
Open an issue first if you want to propose changes.

---


---
description: Unity build instructions for Blind Delivery
---
Explain how to build Blind Delivery from `C:\AIAssistant\AIAccess\Projects\Blind Delivery`. Cover the Editor build entry point `Assets/Scripts/Editor/BuildPipelineRunner.cs` and restate the physics decision: use the new `Unity.U2D.Physics` Core with manual `PhysicsWorld.defaultWorld.Simulate(fixedStep)` and `simulationType = Script`; never `Rigidbody2D`, `Collider2D`, `Physics2D` or the legacy 2D package. Always quote paths containing spaces. $ARGUMENTS

# Moving View

Open `MovingView.unity` and enter Play Mode. The cube is a Resources prefab whose position, rotation, and scale come from an ECS system. Disable **Moving View Demo** in the Hierarchy to despawn it, or enable the object again to request a fresh view.

`MovingViewDemo` records a prefab request in an `EntityCommandBuffer`. `MovingViewMotionSystem` updates `LocalTransform`. The presentation group loads the prefab and synchronizes the instance.

The scene uses Unity's built-in primitive material and lighting. Assign a material for your rendering pipeline if the cube appears pink.

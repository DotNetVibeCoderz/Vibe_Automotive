# Automotive.Net.Adapters.Three

[All packages](README.md)

## SceneImage

`static class` in `Automotive.Net.Adapters.Three`

Renders a scene to an image without a window. Needs a GPU or a software Vulkan/D3D12 driver.

| Member | Description |
|---|---|
| `byte[] Render(SceneModel model, int width, int height, double time = 0, uint background = 14476257)` |  |

## ThreeSceneBinding

`class` in `Automotive.Net.Adapters.Three`

Creates a ThreeNet scene from a `SceneModel` and plays its animation. Both are Y-up in metres.

| Member | Description |
|---|---|
| `new ThreeSceneBinding(SceneModel model, uint background = 14476257, float brightness = 1)` |  |
| `SceneModel Model` |  |
| `Scene Scene` |  |
| `Node Camera` |  |
| `Vector3 FollowPosition` | Position of the node the camera should follow. |
| `void Update(double seconds)` | Moves animated nodes to a point in time. Call it from the render callback. |
| `void PlaceCamera(float yaw, float pitch, float distance)` | Places the camera on an orbit around the target. Angles in degrees. |

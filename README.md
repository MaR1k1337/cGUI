# Complected Graphical User Interface

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Engine: Agnostic](https://img.shields.io/badge/Engine-Agnostic-orange.svg)](https://github.com/cry-1337/cGUI)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](https://github.com/cry-1337/cGUI/pulls)

**Complected Graphical User Interface (cGUI)** is a high-performance, engine-agnostic GUI framework designed with a **Zero-GC** philosophy. Built for environments where every CPU cycle and byte of memory matters, cGUI provides a robust element system and rendering pipeline that operates entirely without heap allocations.

## 💡 Core Philosophy: Engine Independence

The primary goal of **cGUI** is to separate GUI logic from the rendering backend. While it provides a high-performance implementation for **Unity**, the core architecture is **engine-agnostic**. 

By leveraging an abstract rendering context (`IMeshRenderContext`), cGUI can be integrated into custom DirectX/Vulkan engines, Godot, or any other framework requiring a high-speed, allocation-free interface.

## 🔥 Key Features

* **Zero-GC Core:** No `GC.Alloc` during layout calculation, element updates, zero-alloc text rendering, or mesh assembly.
* **Modular Element System:** A specialized architecture for building UI components (Buttons, Panels, ScrollPanels, TextElements) that works independently of engine-specific objects like MonoBehaviours.
* **Zero-GC Text Rendering:** High-speed bitmap font atlas text rendering with in-place number formatting and zero string heap allocations per frame.
* **Scrollable Containers & Clipping:** Flexible `ScrollPanelElement` with `IScrollable` interface and pixel-perfect UV scissor clipping.
* **Abstract Rendering Context:** Easily implement your own backend by fulfilling the `IMeshRenderContext` interface.
* **Blittable Data Handling:** Optimized for high-speed memory copying (blitting) of vertex and index data, ideal for modern graphics APIs.
* **XR & Mobile Optimized:** Dramatically reduces CPU overhead and thermal throttling, ensuring a rock-solid frame rate for performance-critical applications.

## 🏗 Technical Deep-Dive

### Boxing & Allocation Prevention
Core per-frame loops (event spreading, scrolling visibility clipping, layout computation, color tweening, text formatting, and mesh batching) avoid boxing and closure allocations. Value-type events (`readonly struct`) and geometry structs (`Vertex`, `GUIRectangle`, `GUIColor`) are passed by `in` reference, while render contexts and element buffers are pre-allocated classes reused across frames.

### Draw Call Batching & Dirty Caching
Consecutive quads and text glyphs sharing the same material, rotation, material property block, scissor rect, and sort order are automatically merged into a single `SubMesh` and `DrawMesh` call. Elements track dirty state (bounds, clip rect, color/tween progress, text buffer changes) and skip rebuilding unchanged geometry, while `UnityMeshRenderGraphics` reuses persistent GPU vertex/index buffers without calling `Mesh.Clear()` every frame.

### Memory Efficiency
* **`ref` & `in` Parameters:** Heavy vertex and element data are passed by reference to minimize stack copying.
* **Capacity Pre-allocation:** Render contexts, element buffers, and text character buffers are designed to be reused with pre-allocated internal arrays, preventing array resizing during critical frames.

## 📊 Performance Comparison

| Metric | Standard UI Frameworks | **cGUI** |
| :--- | :--- | :--- |
| **GC Pressure** | High (Layout/Rebuild/Text) | **Zero (Stable)** |
| **Object Model** | Heavy Engine Objects (`MonoBehaviour`) | **Lightweight Pre-allocated Elements + Struct Events/Geometry** |
| **Backend** | Engine-Locked | **Modular Core + Unity Render Backend** |
| **Draw Calls** | Often Unbatched / Dirty Canvas Rebuilds | **Automatic Quad & Glyph Batching + Dirty Mesh Caching** |
| **Boxing** | Common (Interfaces/Enums) | **Eliminated on Per-Frame Hot Paths** |

## 🎯 Ideal Use Cases

1.  **Engine-Agnostic Tools:** Libraries and tools that need to run across different game engines or custom frameworks.
2.  **High-Frequency HUDs & Text:** Real-time tactical displays, FPS counters, and mini-maps updating every frame without GC spikes.
3.  **XR Overlays:** Performance-critical interfaces for Meta Quest, Vision Pro, and other mobile XR headsets.
4.  **Professional Editor Tools:** Creating responsive, data-heavy custom editors without interface lag.

## 📄 License
This project is licensed under the MIT License - see the [LICENSE](https://github.com/cry-1337/cGUI/blob/main/LICENSE) file for details.

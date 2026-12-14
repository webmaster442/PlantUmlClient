# PlantUmlClient

A simple command line client for rendering PlantUML diagrams via the official PlantUML server via HTTP GET requests. Since the PlantUML server is stateless, this client can be used to render diagrams without needing to install any additional software.

The client reads PlantUML source code from standard input, encodes it, and sends it to the PlantUML server for rendering. Rendering is done in SVG format and the resulting SVG is printed to standard output.

Since the client makes HTTP GET requests, there is a limit on the size of the PlantUML source code that can be rendered. If the source code is too large, the server may return an error. In such cases, consider using a local PlantUML installation or splitting the diagram into smaller parts.


Results are cached by the client to avoid unnecessary requests to the server. The cache is stored in the user's home directory under `plantumlcache`. file. If the same PlantUML source code is rendered multiple times, the client will use the cached result instead of making a new request to the server.

> Note: This project is not affiliated with PlantUML or its maintainers. See the [PlantUML website](https://plantuml.com/) for more information.

## Example Usage

```bash
cat diagram.puml | plantuml-client > diagram.svg
```

## Platform Support

The client is written in C# and it's published with .NET AOT compilation for Linux and Windows.

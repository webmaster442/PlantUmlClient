# PlantUmlClient

A simple command line client for rendering PlantUML diagrams via the official PlantUML server via HTTP GET requests.
Since the PlantUML server is stateless, this client can be used to render diagrams without needing to install any 
additional software.

The client reads PlantUML source code from standard input, encodes it, and sends it to the PlantUML server for 
rendering. Rendering is done in SVG format and the resulting SVG is printed to standard output.

Since the client makes HTTP GET requests, there is a limit on the size of the PlantUML source code that can be 
rendered. If the source code is too large, the server may return an error. In such cases, consider using a local 
PlantUML installation or splitting the diagram into smaller parts.

Results are cached by the client to avoid unnecessary requests to the server. The cache is stored in the user's home
directory in the `.plantumlcache` file. If the same PlantUML source code is rendered multiple times, the client will
use the cached result instead of making a new request to the server.

The cache has a default maximum logical size of 25 MiB. Reaching the limit removes up to 10 of the oldest entries at a
time until the cache size is at or below the limit.

> Note: This project is not affiliated with PlantUML or its maintainers. See the [PlantUML website](https://plantuml.com/) for more information.

## Example Usage

```bash
cat diagram.puml | plantuml-client > diagram.svg
```

## Platform Support

The client is written in C# and it's published with .NET AOT compilation for Linux and Windows.

## Arguments

Arguments may be supplied in any order, at most once each. Unknown arguments, missing values, and duplicate arguments are rejected.

- `--server <url>`: Optional argument. The absolute HTTP or HTTPS URL of the PlantUML server to use for rendering. Defaults to `https://www.plantuml.com/plantuml`.

- `--timeout <seconds>`: Optional argument. The timeout in seconds for cache operations and rendering. Must be an integer between 5 and 4,294,967 seconds. Defaults to 15 seconds.

- `--post`: Optional flag. If specified, the client will use HTTP POST requests instead of GET requests for rendering. Recommended for large diagrams that may exceed the URL length limit of GET requests.

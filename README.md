# Named Pipe IPC Project

This project demonstrates inter-process communication in C# using Named Pipes.

## Projects

### Master
The Master process:
- Starts multiple Agent processes
- Generates a random target number
- Sends the number to all agents
- Waits asynchronously for responses
- Detects the winning agent
- Measures execution time
- Optionally assigns CPU affinity

### Agent
The Agent process:
- Connects to the Named Pipe
- Receives the target number
- Randomly guesses numbers
- Sends result back to Master when correct

## Technologies
- C#
- .NET
- Named Pipes
- async/await
- Multithreading
- ProcessorAffinity

# My Shell 

A simple shell I built in C#. It works like bash or zsh, but simpler!

## What Can It Do?

**Run commands:**
```
$ echo hello world
hello world

$ pwd
/Users/Abdullah

$ cd /tmp
```

**Tab completion** - Type part of a command, press Tab:
```
$ ech[TAB]
$ echo 
```

**History** - Press Up/Down arrows to see old commands:
```
$ [UP ARROW]
$ echo hello    ← your last command appears
```

**Pipes** - Send output from one command to another:
```
$ echo hello | cat
hello

$ history | grep echo | wc -l
```

**Redirects** - Connect a command to files, including inside a pipe:
```
$ echo hello > file.txt        ← save output
$ echo again >> file.txt       ← add to the end
$ ls missing 2> errors.txt     ← save error messages (2>> adds to the end)
$ sort < file.txt | uniq > sorted.txt
```

**Variables** - `$NAME`, `${NAME}` and `~` are replaced with their values:
```
$ echo "$HOME has ${USER}'s files"
$ echo '$HOME'                 ← single quotes keep it as is
$HOME
$ cd ~/projects
```

**Exit status** - `$?` is the result of the last command. `&&` runs the next command if the last one worked, `||` if it failed:
```
$ mkdir demo && cd demo
$ ls missing || echo "failed with $?"
```

## Built-in Commands

| Command | What it does |
|---------|-------------|
| `echo text` | Prints text |
| `pwd` | Shows current folder |
| `cd folder` | Go to folder |
| `type cmd` | Is it builtin or external? |
| `history` | Show all past commands |
| `history 5` | Show last 5 commands |
| `history -r file` | Load history from file |
| `history -w file` | Save history to file |
| `history -a file` | Add new commands to file |
| `exit` | Close the shell with the last command's status |
| `exit 3` | Close the shell with status 3 |

Anything else, like `cat` or `ls`, is a normal program found through your `PATH`.

## How to Run

You need the .NET 9 SDK on macOS or Linux.

```bash
dotnet run
```

Run the tests:

```bash
dotnet test codecrafters-shell.sln
```

History is saved in `~/.shell_history`. Set `HISTFILE` to use another file.

## What It Can't Do

It has no `;`, background jobs (`&`), wildcards (`*`), `2>&1`, `$(command)`, or a way to set variables.

## Project Files

```
src/
├── Builtins/        ← echo, cd, pwd, history, etc.
├── Execution/       ← Running programs and pipes
├── Parsing/         ← Understanding what you typed
├── Shell/           ← Main loop and keyboard input
└── Utils/           ← Helper stuff
tests/
└── Shell.Tests/     ← xUnit tests
```

## Built With

- C# / .NET 9.0

## License

[MIT](LICENSE)

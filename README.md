B2R2.FsOptParse: An F# Command Line Parsing Library
===============================================

B2R2.FsOptParse library (B2R2.FsOptParse.dll) implements command-line parsing
APIs that are succinct and clean. It is completely written in a single F# file
(fs). It is very intuitive to use, and also provides lots of convenient
command-line parsing features.

B2R2.FsOptParse exposes just two functions: `OptParse.Parse` and
`OptParse.PrintUsage`. The `OptParse.Parse` function takes in a specification
of command line options, a list of arguments from a user, and an initial state
as input. It then parses the input arguments and calls the callback function of
each option it encounters, which turns the state into the next one. Finally, it
returns the arguments that are not options, and every argument after `--`,
along with the final state. An unknown option raises `RuntimeError`, and a help
option raises `HelpRequested`. The `OptParse.PrintUsage` function prints out a
well-formed usage based on a given specification, leaving it to the caller
whether to terminate the program.

Build
-----
B2R2.FsOptParse targets .NET Standard 2.1 as well as .NET 8.0, 10.0, and 11.0.
Simply type `dotnet build` in a terminal.
Type `dotnet test` to run the unit tests.

Package
-------
Available in NuGet.

[![NuGet Status](https://img.shields.io/nuget/v/B2R2.FsOptParse.svg?style=flat)](https://www.nuget.org/packages/B2R2.FsOptParse/)

Example
-------

The src/OptTest.fsx file contains an example usage. Run it with
`dotnet fsi src/OptTest.fsx -- --req hello -x 42 -y`, where `--` keeps
`dotnet fsi` from taking options such as `-h` as its own.

```fsharp
open B2R2.FsOptParse

/// Option state.
type OptState =
  { OptX: int
    OptY: bool
    OptZ: string }

/// Default option state.
let defaultOpts =
  { OptX = 0
    OptY = false
    OptZ = "" }

/// An example command line specification, which is a list of CmdOpts. Each
/// CmdOpt describes a command line option (switch) that is specified with
/// either a short (a single-dash option) or long option (a double-dash option).
let spec =
  [ (* This option can be specified with -x <NUM>. There is an extra argument to
       specify a value in integer. *)
    CmdOpt((* description of the option *)
           descr = "this is a testing param X",
           (* how many extra arguments must a user give? *)
           extra = 1,
           (* callback sets up the option and returns it *)
           callback = (fun opts arg -> { opts with OptX = int arg[0] }),
           (* use a short option style -x *)
           short = "-x")

    (* This option can be specified with -y. There is no extra argument. This
       option just sets a flag, OptY. *)
    CmdOpt((* description of the option *)
           descr = "this is a testing param Y",
           (* set the option to be true *)
           callback = (fun opts _ -> { opts with OptY = true }),
           (* use a short option style (-y) *)
           short = "-y",
           (* also use a long option style (--yoohoo) *)
           long = "--yoohoo")

    (* This option shows the usage: parsing raises HelpRequested on it. *)
    CmdOpt((* description of the option *)
           descr = "show this usage",
           short = "-h",
           long = "--help",
           help = true)

    (* A dummy option to pretty-print the usage *)
    CmdOpt((* description of the option *)
           descr = "",
           dummy = true)

    CmdOpt((* description of the option *)
           descr = "[Required Options]",
           dummy = true)

    (* The last option is a required one: parsing raises RuntimeError when a
       user leaves it out. It takes one extra argument, which the callback
       stores in OptZ. *)
    CmdOpt((* description of the option *)
           descr = "required parameter <STRING>",
           (* callback to set the OptZ value *)
           callback = (fun opts arg -> { opts with OptZ = arg[0] }),
           (* specifying this is a required option *)
           required = true,
           (* one extra argument, the <STRING> *)
           extra = 1,
           (* use only a long option style *)
           long = "--req") ]

let _ =
  let prog = "opttest.fsx"
  (* fsi.CommandLineArgs starts with the script; a compiled program passes
     the argv of its main instead. *)
  let args = fsi.CommandLineArgs[1..]
  try
    let left, opts = OptParse.Parse(spec, args, defaultOpts)
    printfn $"Rest args: {left}, x: {opts.OptX}, y: {opts.OptY}, z: {opts.OptZ}"
    0
  with
  | HelpRequested ->
    OptParse.PrintUsage(spec, prog)
    exit 0
  | SpecError msg ->
    eprintfn "Invalid spec: %s" msg
    exit 1
  | RuntimeError msg ->
    eprintfn "Invalid args given by user: %s" msg
    OptParse.PrintUsage(spec, prog)
    exit 1
```

Given the above `spec`, FsOptParse will construct a usage string as follows:
```
Usage: opttest.fsx --req <STRING> [opts...]

-x <OPT>           : this is a testing param X
-y, --yoohoo       : this is a testing param Y
-h, --help         : show this usage

[Required Options]
--req <STRING>     : required parameter <STRING>
```

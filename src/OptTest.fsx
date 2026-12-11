(*
  B2R2.FsOptParse - FSharp-based Command Line Argument Parsing

  Author: Sang Kil Cha <sangkil.cha@gmail.com>

  Copyright (c) 2014 Sang Kil Cha

  Permission is hereby granted, free of charge, to any person obtaining a copy
  of this software and associated documentation files (the "Software"), to deal
  in the Software without restriction, including without limitation the rights
  to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
  copies of the Software, and to permit persons to whom the Software is
  furnished to do so, subject to the following conditions:

  The above copyright notice and this permission notice shall be included in
  all copies or substantial portions of the Software.

  THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
  IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
  FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
  AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
  LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
  OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
  THE SOFTWARE.
*)

#load "FsOptParse.fs"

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

// vim: set tw=80 sts=2 sw=2:

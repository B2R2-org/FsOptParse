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

module B2R2.FsOptParse.Tests.Usage

open System
open Microsoft.VisualStudio.TestTools.UnitTesting
open B2R2.FsOptParse

type private Opt = CmdOpt<unit, string>

let private spec =
  [ Opt(descr = "set the flag", short = "-f", long = "--flag")
    Opt(descr = "add a <value>", short = "-v", extra = 1)
    Opt(descr = "", dummy = true)
    Opt(descr = "[Required]", dummy = true)
    Opt(descr = "the <input> file",
        long = "--input",
        extra = 1,
        required = true) ]

let private makeFormatter form (preCallback: unit -> unit) =
  { new IUsageFormatter with
      member _.UsageForm = form
      member _.UsagePreCallback() = preCallback () }

let private printUsage spec formatter =
  ConsoleCapture.captureOut (fun () ->
    OptParse.PrintUsage(spec, "prog", formatter, ignore))
  |> snd

let private lines (ls: string list) =
  ls |> List.map (fun l -> l + Environment.NewLine) |> String.concat ""

[<TestClass>]
type UsageTests() =

  [<TestMethod>]
  member _.``PrintUsage aligns the descriptions of options``() =
    let expected =
      lines [ "Usage: prog --input <input> [opts...]"
              ""
              "-f, --flag          : set the flag"
              "-v <value>          : add a <value>"
              ""
              "[Required]"
              "--input <input>     : the <input> file"
              "" ]
    Assert.AreEqual<string>(expected, printUsage spec (makeFormatter "" ignore))

  [<TestMethod>]
  member _.``PrintUsage fills in a custom usage form``() =
    let formatter = makeFormatter "run %p with %o" ignore
    let output = printUsage spec formatter
    Assert.StartsWith("run prog with --input <input> [opts...]", output)

  [<TestMethod>]
  member _.``PrintUsage calls the pre-callback before the usage line``() =
    let formatter = makeFormatter "" (fun () -> Console.Write "PRE|")
    let output = printUsage spec formatter
    Assert.StartsWith("PRE|Usage: prog", output)

  [<TestMethod>]
  member _.``PrintUsage shows OPT when the description names no value``() =
    let spec = [ Opt(descr = "a value", short = "-v", extra = 1) ]
    let output = printUsage spec (makeFormatter "" ignore)
    Assert.Contains("-v <OPT>     : a value", output)

  [<TestMethod>]
  member _.``PrintUsage shows a placeholder for every extra argument``() =
    let spec =
      [ Opt(descr = "a pair", short = "-p", extra = 2)
        Opt(descr = "from <src>", short = "-c", extra = 2)
        Opt(descr = "from <src> to <dst> via <hop>", short = "-m", extra = 2) ]
    let output = printUsage spec (makeFormatter "" ignore)
    Assert.Contains("-p <OPT> <OPT>     : a pair", output)
    Assert.Contains("-c <src> <OPT>     : from <src>", output)
    Assert.Contains("-m <src> <dst>     : from <src>", output)

  [<TestMethod>]
  member _.``PrintUsage takes placeholders with dashes``() =
    let spec = [ Opt(descr = "the <file-name>", short = "-f", extra = 1) ]
    let output = printUsage spec (makeFormatter "" ignore)
    Assert.Contains("-f <file-name>     : the <file-name>", output)

  [<TestMethod>]
  member _.``PrintUsage prints a null description as an empty one``() =
    let descr: string = null
    let spec = [ Opt(descr = descr, short = "-n", extra = 1) ]
    let output = printUsage spec (makeFormatter "" ignore)
    Assert.Contains("-n <OPT>     : " + Environment.NewLine, output)

  [<TestMethod>]
  member _.``PrintUsage prints descriptions with the given printer``() =
    let printer (d: string) = Console.WriteLine("*" + d + "*")
    let spec = [ Opt(descr = "d", short = "-a", descrPrinter = printer) ]
    let output = printUsage spec (makeFormatter "" ignore)
    Assert.Contains("-a     : *d*", output)

  [<TestMethod>]
  member _.``PrintUsage returns what the termination function returns``() =
    let formatter = makeFormatter "" ignore
    let result, _ =
      ConsoleCapture.captureOut (fun () ->
        OptParse.PrintUsage(spec, "prog", formatter, fun () -> 42))
    Assert.AreEqual<int>(42, result)

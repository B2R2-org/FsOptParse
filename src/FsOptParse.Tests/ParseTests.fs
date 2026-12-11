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

module B2R2.FsOptParse.Tests.Parse

open Microsoft.VisualStudio.TestTools.UnitTesting
open B2R2.FsOptParse

type private State =
  { Flag: bool
    Values: string list }

let private init = { Flag = false; Values = [] }

let private setFlag state _ = { state with Flag = true }

let private addValues state (args: string[]) =
  { state with Values = state.Values @ List.ofArray args }

let private spec: CmdOpt<State, string> list =
  [ CmdOpt(descr = "set the flag",
           short = "-f",
           long = "--flag",
           callback = setFlag)
    CmdOpt(descr = "add a <value>",
           short = "-v",
           long = "--value",
           extra = 1,
           callback = addValues)
    CmdOpt(descr = "add <a> and <b>",
           long = "--pair",
           extra = 2,
           callback = addValues)
    CmdOpt(descr = "show the usage",
           short = "-h",
           long = "--help",
           help = true) ]

let private parse args = OptParse.Parse(spec, args, init)

let private assertParsed (rest, state) args =
  Assert.AreEqual<string list * State>((rest, state), parse args)

[<TestClass>]
type ParseTests() =

  [<TestMethod>]
  member _.``Parse returns the initial state for no arguments``() =
    assertParsed ([], init) [||]

  [<TestMethod>]
  member _.``Parse matches a short option``() =
    assertParsed ([], { init with Flag = true }) [| "-f" |]

  [<TestMethod>]
  member _.``Parse matches a long option``() =
    assertParsed ([], { init with Flag = true }) [| "--flag" |]

  [<TestMethod>]
  member _.``Parse hands the extra argument to the callback``() =
    assertParsed ([], { init with Values = [ "1" ] }) [| "-v"; "1" |]

  [<TestMethod>]
  member _.``Parse takes an extra argument glued to a short option``() =
    assertParsed ([], { init with Values = [ "1" ] }) [| "-v1" |]

  [<TestMethod>]
  member _.``Parse matches a glued short option character by character``() =
    (* A culture-aware comparison would ignore the soft hyphen after the dash
       and take the argument for -v with the value v1. *)
    Assert.ThrowsExactly<RuntimeError>(fun () ->
      parse [| "-\u00ADv1" |] |> ignore)
    |> ignore

  [<TestMethod>]
  member _.``Parse takes an extra argument after an equals sign``() =
    assertParsed ([], { init with Values = [ "1" ] }) [| "--value=1" |]

  [<TestMethod>]
  member _.``Parse rejects a value given to an option that takes none``() =
    Assert.ThrowsExactly<RuntimeError>(fun () ->
      parse [| "--flag=1" |] |> ignore)
    |> ignore
    Assert.ThrowsExactly<RuntimeError>(fun () ->
      parse [| "-f=1" |] |> ignore)
    |> ignore

  [<TestMethod>]
  member _.``Parse hands several extra arguments to the callback``() =
    assertParsed ([], { init with Values = [ "a"; "b" ] })
      [| "--pair"; "a"; "b" |]

  [<TestMethod>]
  member _.``Parse keeps the unmatched arguments in order``() =
    assertParsed ([ "a"; "b"; "c" ], { Flag = true; Values = [ "1" ] })
      [| "a"; "-f"; "b"; "-v"; "1"; "c" |]

  [<TestMethod>]
  member _.``Parse rejects an unknown option``() =
    let e =
      Assert.ThrowsExactly<RuntimeError>(fun () ->
        parse [| "a"; "--flga" |] |> ignore)
    Assert.Contains("--flga", e.Message)
    Assert.ThrowsExactly<RuntimeError>(fun () -> parse [| "-q" |] |> ignore)
    |> ignore

  [<TestMethod>]
  member _.``Parse takes a lone dash as an argument``() =
    assertParsed ([ "-" ], { init with Flag = true }) [| "-"; "-f" |]

  [<TestMethod>]
  member _.``Parse leaves every argument after -- unmatched``() =
    assertParsed ([ "a"; "-f"; "--value"; "--" ], { init with Flag = true })
      [| "-f"; "a"; "--"; "-f"; "--value"; "--" |]

  [<TestMethod>]
  member _.``Parse calls the callback for every occurrence``() =
    assertParsed ([], { init with Values = [ "1"; "2" ] })
      [| "-v"; "1"; "--value"; "2" |]

  [<TestMethod>]
  member _.``Parse takes an option-like extra argument as a value``() =
    assertParsed ([], { init with Values = [ "-f" ] }) [| "-v"; "-f" |]

  [<TestMethod>]
  member _.``Parse fails when an extra argument is missing``() =
    Assert.ThrowsExactly<RuntimeError>(fun () ->
      parse [| "--pair"; "a" |] |> ignore)
    |> ignore

  [<TestMethod>]
  member _.``Parse accepts a required option that is given``() =
    let spec = [ CmdOpt(descr = "d", long = "--req", required = true) ]
    let rest, () = OptParse.Parse(spec, [| "--req" |], ())
    Assert.AreEqual<string list>([], rest)

  [<TestMethod>]
  member _.``Parse raises HelpRequested for a help option``() =
    Assert.ThrowsExactly<HelpRequested>(fun () ->
      parse [| "-f"; "--help" |] |> ignore)
    |> ignore

  [<TestMethod>]
  member _.``Parse raises HelpRequested before checking required options``() =
    let spec =
      [ CmdOpt(descr = "d", long = "--req", required = true)
        CmdOpt(descr = "h", short = "-h", help = true) ]
    Assert.ThrowsExactly<HelpRequested>(fun () ->
      OptParse.Parse(spec, [| "-h" |], ()) |> ignore)
    |> ignore

  [<TestMethod>]
  member _.``Parse names the required options that are missing``() =
    let spec =
      [ CmdOpt(descr = "d", long = "--req", required = true)
        CmdOpt(descr = "e", short = "-x", long = "--other", required = true) ]
    let e =
      Assert.ThrowsExactly<RuntimeError>(fun () ->
        OptParse.Parse(spec, [||], ()) |> ignore)
    Assert.Contains("--req", e.Message)
    Assert.Contains("-x", e.Message)

  [<TestMethod>]
  member _.``Parse turns a failing callback into RuntimeError``() =
    let spec =
      [ CmdOpt(descr = "d",
               long = "--num",
               extra = 1,
               callback = fun () (args: string[]) -> int args[0] |> ignore) ]
    let e, err =
      ConsoleCapture.captureErr (fun () ->
        Assert.ThrowsExactly<RuntimeError>(fun () ->
          OptParse.Parse(spec, [| "--num"; "x" |], ()) |> ignore))
    Assert.Contains("--num", e.Message)
    Assert.AreEqual<string>("", err)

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

module B2R2.FsOptParse.Tests.Spec

open System
open Microsoft.VisualStudio.TestTools.UnitTesting
open B2R2.FsOptParse

type private Opt = CmdOpt<unit, string>

(* The spec is built inside the parse, so that these tests hold whether a bad
   option is rejected when it is built or when it is parsed. *)
let private parseWith (makeSpec: unit -> Opt list) =
  OptParse.Parse(makeSpec (), "prog", [||], ()) |> ignore

[<TestClass>]
type SpecTests() =

  [<TestMethod>]
  member _.``CmdOpt defaults its optional fields``() =
    let opt = Opt(descr = "d")
    Assert.IsFalse opt.Required
    Assert.AreEqual<int>(0, opt.Extra)
    Assert.IsFalse opt.Help
    Assert.AreEqual<string>("", opt.Short)
    Assert.AreEqual<string>("", opt.Long)
    Assert.IsFalse opt.Dummy

  [<TestMethod>]
  member _.``CmdOpt adds the dash a short option lacks``() =
    Assert.AreEqual<string>("-x", Opt(descr = "d", short = "x").Short)

  [<TestMethod>]
  member _.``CmdOpt drops extra dashes of a short option``() =
    Assert.AreEqual<string>("-x", Opt(descr = "d", short = "--x").Short)

  [<TestMethod>]
  member _.``CmdOpt adds the dashes a long option lacks``() =
    Assert.AreEqual<string>("--all", Opt(descr = "d", long = "all").Long)
    Assert.AreEqual<string>("--all", Opt(descr = "d", long = "-all").Long)

  [<TestMethod>]
  member _.``CmdOpt is not equal to null or to a non-option``() =
    let opt = Opt(descr = "d", short = "-a")
    Assert.IsFalse(opt.Equals(null))
    Assert.IsFalse(opt.Equals("-a"))

  [<TestMethod>]
  member _.``CmdOpt sorts after null``() =
    let opt = Opt(descr = "d", short = "-a") :> IComparable
    Assert.IsTrue(opt.CompareTo(null) > 0)

  [<TestMethod>]
  member _.``CmdOpt cannot be compared with a non-option``() =
    let opt = Opt(descr = "d", short = "-a") :> IComparable
    Assert.ThrowsExactly<ArgumentException>(fun () ->
      opt.CompareTo("-a") |> ignore)
    |> ignore

  [<TestMethod>]
  member _.``Parse rejects a short option of several letters``() =
    Assert.ThrowsExactly<SpecError>(fun () ->
      parseWith (fun () -> [ Opt(descr = "d", short = "-ab") ]))
    |> ignore

  [<TestMethod>]
  member _.``Parse rejects a short option made only of dashes``() =
    Assert.ThrowsExactly<SpecError>(fun () ->
      parseWith (fun () -> [ Opt(descr = "d", short = "-") ]))
    |> ignore

  [<TestMethod>]
  member _.``Parse rejects a long option made only of dashes``() =
    Assert.ThrowsExactly<SpecError>(fun () ->
      parseWith (fun () -> [ Opt(descr = "d", long = "--") ]))
    |> ignore

  [<TestMethod>]
  member _.``Parse rejects a negative number of extra arguments``() =
    let e =
      Assert.ThrowsExactly<SpecError>(fun () ->
        parseWith (fun () -> [ Opt(descr = "d", short = "-a", extra = -1) ]))
    Assert.Contains("non-negative", e.Message)

  [<TestMethod>]
  member _.``Parse rejects an option without a name``() =
    Assert.ThrowsExactly<SpecError>(fun () ->
      parseWith (fun () -> [ Opt(descr = "d") ]))
    |> ignore

  [<TestMethod>]
  member _.``Parse rejects two options of the same name``() =
    Assert.ThrowsExactly<SpecError>(fun () ->
      parseWith (fun () ->
        [ Opt(descr = "d", short = "-a")
          Opt(descr = "e", short = "-a", long = "--all") ]))
    |> ignore

  [<TestMethod>]
  member _.``Parse accepts dummy options without a name``() =
    parseWith (fun () ->
      [ Opt(descr = "", dummy = true)
        Opt(descr = "[Section]", dummy = true) ])

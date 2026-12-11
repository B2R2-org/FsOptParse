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

/// Captures what the parser writes to the console.
module B2R2.FsOptParse.Tests.ConsoleCapture

open System
open System.IO

let private capture (get: unit -> TextWriter) set f =
  let orig = get ()
  use writer = new StringWriter()
  set (writer :> TextWriter)
  try
    let result = f ()
    result, writer.ToString()
  finally
    set orig

/// Runs the given function with stdout captured, and returns its result along
/// with what it wrote there.
let captureOut f = capture (fun () -> Console.Out) Console.SetOut f

/// Runs the given function with stderr captured, and returns its result along
/// with what it wrote there.
let captureErr f = capture (fun () -> Console.Error) Console.SetError f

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

namespace B2R2.FsOptParse

open System
open System.Collections.Generic
open System.Text.RegularExpressions

/// Signals that a spec is invalid, such as an option without a name or two
/// options of the same name.
exception SpecError of Message: string

/// Signals that the command-line arguments do not follow the spec, such as a
/// required option or an extra argument left out, or a callback failing.
exception RuntimeError of Message: string

/// Represents how the first line of a usage reads.
type IUsageFormatter =
  /// Gets the form of the usage line, where "%p" stands for the program name
  /// and "%o" for the required options followed by "[opts...]". An empty form
  /// reads "Usage: %p %o".
  abstract UsageForm: string

  /// Runs right before the usage is printed.
  abstract UsagePreCallback: unit -> unit

/// Represents a command-line option, or a line of text in the usage when it is
/// a dummy. 'Ctx is the type of the state that the callbacks thread through a
/// parse, and 'Desc is the type of the description.
type CmdOpt<'Ctx, 'Desc>
  /// <summary>
  /// Creates an option, or a dummy that only prints its description as a line
  /// of the usage.
  /// </summary>
  /// <param name="descr">The description shown in the usage. The names it puts
  /// in angle brackets, such as <c>&lt;file&gt;</c>, name the extra arguments
  /// in the usage, in order; the ones it leaves unnamed show as
  /// <c>&lt;OPT&gt;</c>.</param>
  /// <param name="callback">The function that takes the current state and the
  /// extra arguments of the option, and returns the next state. By default, it
  /// returns the state as is.</param>
  /// <param name="required">Whether a parse fails without the option. False by
  /// default.</param>
  /// <param name="extra">The number of arguments that follow the option, zero
  /// by default. The first one may also be glued to a short name
  /// (<c>-x1</c>) or follow an equals sign (<c>--name=1</c>).</param>
  /// <param name="help">Whether the option prints the usage and exits the
  /// program with code 0. False by default.</param>
  /// <param name="short">The short name, a dash and one character, such as
  /// <c>-v</c>; a missing dash is added. An option that is not a dummy needs a
  /// short name, a long name, or both.</param>
  /// <param name="long">The long name, two dashes and a word, such as
  /// <c>--verbose</c>; missing dashes are added.</param>
  /// <param name="dummy">Whether the option is a dummy, such as a blank line or
  /// a section title, which matches no argument. False by default.</param>
  /// <param name="descrPrinter">The function that prints the description
  /// followed by a newline. By default, it writes the description as a string
  /// to stdout.</param>
  /// <exception cref="T:B2R2.FsOptParse.SpecError">Thrown when a name or the
  /// number of extra arguments is invalid, or when an option that is not a
  /// dummy has no name.</exception>
  (descr: 'Desc,
   ?callback,
   ?required,
   ?extra,
   ?help,
   ?short,
   ?long,
   ?dummy,
   ?descrPrinter) =

  let cbDefault ctx _args = ctx

  let sanitizeExtra (n: int) =
    if n < 0 then raise <| SpecError "Extra field should be non-negative"
    else n

  let sanitizeShort (opt: string) =
    if opt.Length = 0 then
      opt
    else
      let name = opt.TrimStart '-'
      if name.Length = 1 then "-" + name
      else raise <| SpecError $"Invalid short option {opt} is given"

  let sanitizeLong (opt: string) =
    if opt.Length = 0 then
      opt
    else
      let name = opt.TrimStart '-'
      if name.Length > 0 then "--" + name
      else raise <| SpecError $"Invalid long option {opt} is given"

  let assertNamed dummy (short: string) (long: string) =
    if dummy || short.Length > 0 || long.Length > 0 then ()
    else raise <| SpecError "Optstring not given"

  let callback = defaultArg callback cbDefault

  let required = defaultArg required false

  let extra = defaultArg extra 0 |> sanitizeExtra

  let help = defaultArg help false

  let short = defaultArg short "" |> sanitizeShort

  let long = defaultArg long "" |> sanitizeLong

  let dummy = defaultArg dummy false

  do assertNamed dummy short long

  /// Gets the description of the option.
  member _.Descr with get(): 'Desc = descr

  /// Gets the function that takes the current state and the extra arguments of
  /// the option, and returns the next state.
  member _.Callback with get(): 'Ctx -> string[] -> 'Ctx = callback

  /// Tells whether a parse fails without the option.
  member _.Required with get(): bool = required

  /// Gets the number of arguments that follow the option.
  member _.Extra with get(): int = extra

  /// Tells whether the option prints the usage and exits the program.
  member _.Help with get(): bool = help

  /// Gets the short name, such as "-v", or "" when the option has none.
  member _.Short with get(): string = short

  /// Gets the long name, such as "--verbose", or "" when the option has none.
  member _.Long with get(): string = long

  /// Tells whether the option only prints its description as a line of the
  /// usage.
  member _.Dummy with get(): bool = dummy

  /// Prints the description of the option with its description printer.
  member _.PrintDesc() =
    defaultArg descrPrinter (fun d -> Console.WriteLine(string d))
    <| descr

  interface IComparable<CmdOpt<'Ctx, 'Desc>> with
    member this.CompareTo obj =
      compare (this.Short, this.Long) (obj.Short, obj.Long)

  interface IComparable with
    member this.CompareTo obj =
      match obj with
      | :? CmdOpt<'Ctx, 'Desc> as obj -> (this :> IComparable<_>).CompareTo obj
      | null -> 1
      | _ -> invalidArg (nameof obj) "Not an option"

  interface IEquatable<CmdOpt<'Ctx, 'Desc>> with
    member this.Equals obj =
      this.Short = obj.Short && this.Long = obj.Long

  override this.Equals obj =
    match obj with
    | :? CmdOpt<'Ctx, 'Desc> as obj -> (this :> IEquatable<_>).Equals obj
    | _ -> false

  override this.GetHashCode() =
    hash (this.Short, this.Long)

[<AutoOpen>]
module private CmdOpt =

  let [<Literal>] ExtraArgPattern = @"<([a-zA-Z0-9_-]+)>"

  let extractExtraArgNames extraCnt descr =
    Regex.Matches(string descr, ExtraArgPattern)
    |> Seq.map (fun m -> m.Groups[1].Value)
    |> Seq.truncate extraCnt
    |> Seq.toList

  (* Shows one placeholder per extra argument: the names the description puts
     in angle brackets, in order, then OPT for the rest. *)
  let getExtraArgString extraCnt descr =
    let names = extractExtraArgNames extraCnt descr
    let unnamed = List.replicate (extraCnt - names.Length) "OPT"
    names @ unnamed |> List.map (fun n -> $" <{n}>") |> String.concat ""

  let getOptName (opt: CmdOpt<_, _>) =
    if opt.Short.Length = 0 then opt.Long else opt.Short

  let getOptSummary reqSet =
    let sb = Text.StringBuilder()
    for reqopt: CmdOpt<_, _> in reqSet do
      let extraArgs = getExtraArgString reqopt.Extra reqopt.Descr
      sb.Append $"{getOptName reqopt}{extraArgs} " |> ignore
    sb.Append("[opts...]").ToString().Trim()

  /// Prints the first line of the usage.
  let printSimpleUsage prog (usageFormatter: IUsageFormatter) reqSet =
    let usgForm = usageFormatter.UsageForm
    let usgForm = if String.length usgForm = 0 then "Usage: %p %o" else usgForm
    let usgForm = usgForm.Replace("%p", prog)
    let usgForm = usgForm.Replace("%o", getOptSummary reqSet)
    usageFormatter.UsagePreCallback()
    Console.Write usgForm
    Console.WriteLine Environment.NewLine

  let getOptUsageString (opt: CmdOpt<_, _>) =
    let long = opt.Long
    let short = opt.Short
    if long.Length > 0 && short.Length > 0 then
      $"{short}, {long}{getExtraArgString opt.Extra opt.Descr}"
    elif long.Length > 0 then
      long + getExtraArgString opt.Extra opt.Descr
    else
      short + getExtraArgString opt.Extra opt.Descr

  let [<Literal>] Margin = 5

  let rec rep acc ch n =
    if n <= 0 then acc
    else rep (ch :: acc) ch (n - 1)

  let fillSpace maxWidth (str: string) =
    let space = maxWidth - str.Length + Margin
    String.concat "" (rep [] " " space)

  let printFullUsage spec maxWidth termFn =
    for opt: CmdOpt<_, _> in spec do
      if opt.Dummy then
        opt.PrintDesc()
      else
        let optstr = getOptUsageString opt
        Console.Write $"{optstr}{fillSpace maxWidth optstr}: "
        opt.PrintDesc()
    Console.WriteLine()
    termFn ()

  /// Prints the whole usage, then calls termFn.
  let showUsage prog usageFormatter spec maxWidth reqSet termFn =
    printSimpleUsage prog usageFormatter reqSet
    printFullUsage spec maxWidth termFn

  let updateOptSet (opt: string) (optSet: HashSet<string>) =
    if opt.Length > 0 then
      if optSet.Contains opt then raise <| SpecError $"Duplicate opt: {opt}"
      else optSet.Add opt |> ignore
    else
      ()

  let checkSpec spec =
    let optSet = HashSet<string>()
    for opt: CmdOpt<_, _> in spec do
      if opt.Dummy then
        ()
      else
        updateOptSet opt.Short optSet
        updateOptSet opt.Long optSet

  let computeMaxWidthAndRequiredOptSet spec =
    List.fold (fun (maxWidth, reqSet) opt ->
      let maxWidth =
        let optLen = getOptUsageString opt |> String.length
        if optLen > maxWidth then optLen else maxWidth
      let reqSet =
        if opt.Required && not opt.Dummy then Set.add opt reqSet
        else reqSet
      maxWidth, reqSet
    ) (0, Set.empty) spec

  let raiseMissingRequired reqSet =
    let names = reqSet |> Seq.map getOptName |> String.concat ", "
    raise <| RuntimeError $"Required options not given: {names}"

  let assertTakesValue extra (name: string) =
    if extra = 0 then raise <| RuntimeError $"{name} takes no argument"
    else ()

  let rec parse left spec args reqSet usage state =
    if Array.isEmpty args then
      if Set.isEmpty reqSet then List.rev left, state
      else raiseMissingRequired reqSet
    else
      let args, left, reqSet, state = specLoop args reqSet left usage state spec
      parse left spec args reqSet usage state

  and specLoop args reqSet left usage state = function
    | [] ->
      args[1..], (args[0] :: left), reqSet, state
    | (opt: CmdOpt<_, _>) :: rest ->
      let m, args, reqSet, state =
        if opt.Dummy then false, args, reqSet, state
        else argMatch opt args reqSet usage state
      if m then args, left, reqSet, state
      else specLoop args reqSet left usage state rest

  and argMatch (opt: CmdOpt<_, _>) args reqSet usage state =
    let argNoMatch = (false, args, reqSet, state)
    let short, long = opt.Short, opt.Long
    let extra = opt.Extra
    if short = args[0] || long = args[0] then
      argMatchRet opt args reqSet extra usage state
    elif short.Length > 0
         && args[0].StartsWith(short, StringComparison.Ordinal)
         && extra > 0 then
      (* Short options can have extra argument without having a space char. *)
      let splittedArg = [| args[0][0..1]; args[0][2..] |]
      let args = Array.concat [ splittedArg; args[1..] ]
      argMatchRet opt args reqSet extra usage state
    elif args[0].Contains("=") then
      let splittedArg = args[0].Split([| '=' |], 2)
      if short = splittedArg.[0] || long = splittedArg.[0] then
        assertTakesValue extra splittedArg[0]
        let args = Array.concat [ splittedArg; args[1..] ]
        argMatchRet opt args reqSet extra usage state
      else
        argNoMatch
    else
      argNoMatch

  and argMatchRet opt args reqSet extra usage state =
    if (args.Length - extra) < 1 then
      raise <| RuntimeError $"Extra arg not given for {args[0]}"
    elif opt.Help then
      usage ()
      exit 0
    else
      let state' =
        try
          opt.Callback state args[1..extra]
        with e ->
          raise <| RuntimeError $"{args[0]}: {e.Message}"
      (true, args[(1 + extra)..], Set.remove opt reqSet, state')

/// Represents the command-line option parser.
type OptParse =

  /// <summary>
  /// Parses the command-line arguments by the spec, calling the callback of
  /// each option given, in order, to thread the state through. An argument
  /// that matches no option, even one that starts with a dash, is left
  /// unmatched. A help option prints the usage and exits the program with code
  /// 0.
  /// </summary>
  /// <param name="spec">The options to parse by.</param>
  /// <param name="usageFormatter">The form of the usage that a help option
  /// prints.</param>
  /// <param name="prog">The program name shown in the usage.</param>
  /// <param name="args">The arguments to parse, without the program
  /// name.</param>
  /// <param name="state">The state to start from.</param>
  /// <returns>The arguments that matched no option, in order, and the final
  /// state.</returns>
  /// <exception cref="T:B2R2.FsOptParse.SpecError">Thrown when two options
  /// share a name.</exception>
  /// <exception cref="T:B2R2.FsOptParse.RuntimeError">Thrown when the
  /// arguments do not follow the spec, or a callback fails.</exception>
  static member Parse(spec, usageFormatter, prog, args: string[], state) =
    checkSpec spec
    let maxwidth, reqSet = computeMaxWidthAndRequiredOptSet spec
    let usage () = showUsage prog usageFormatter spec maxwidth reqSet ignore
    parse [] spec args reqSet usage state

  /// <summary>
  /// Parses the command-line arguments by the spec, as the other overload
  /// does, with a help option printing the usage in the form "Usage: %p %o".
  /// </summary>
  /// <param name="spec">The options to parse by.</param>
  /// <param name="prog">The program name shown in the usage.</param>
  /// <param name="args">The arguments to parse, without the program
  /// name.</param>
  /// <param name="state">The state to start from.</param>
  /// <returns>The arguments that matched no option, in order, and the final
  /// state.</returns>
  /// <exception cref="T:B2R2.FsOptParse.SpecError">Thrown when two options
  /// share a name.</exception>
  /// <exception cref="T:B2R2.FsOptParse.RuntimeError">Thrown when the
  /// arguments do not follow the spec, or a callback fails.</exception>
  static member Parse(spec, prog, args, state) =
    let usageFormatter =
      { new IUsageFormatter with
          member _.UsageForm = ""
          member _.UsagePreCallback() = () }
    OptParse.Parse(spec, usageFormatter, prog, args, state)

  /// <summary>
  /// Prints the usage of the spec to stdout, then calls termFn and returns
  /// what it returns. A termFn that exits the program returns any type, which
  /// lets the call end a match branch of any type.
  /// </summary>
  /// <param name="spec">The options to print.</param>
  /// <param name="prog">The program name shown in the usage.</param>
  /// <param name="usageFormatter">The form of the usage.</param>
  /// <param name="termFn">The function to call after printing.</param>
  /// <returns>What termFn returns.</returns>
  /// <exception cref="T:B2R2.FsOptParse.SpecError">Thrown when two options
  /// share a name.</exception>
  static member PrintUsage(spec, prog, usageFormatter, termFn) =
    checkSpec spec
    let maxwidth, reqSet = computeMaxWidthAndRequiredOptSet spec
    showUsage prog usageFormatter spec maxwidth reqSet termFn

  /// <summary>
  /// Prints the usage of the spec to stdout, then exits the program with code
  /// 1.
  /// </summary>
  /// <param name="spec">The options to print.</param>
  /// <param name="prog">The program name shown in the usage.</param>
  /// <param name="usageFormatter">The form of the usage.</param>
  /// <exception cref="T:B2R2.FsOptParse.SpecError">Thrown when two options
  /// share a name.</exception>
  static member PrintUsage(spec, prog, usageFormatter) =
    OptParse.PrintUsage(spec, prog, usageFormatter, (fun () -> exit 1))

  /// <summary>
  /// Prints the usage of the spec to stdout in the form "Usage: %p %o", then
  /// exits the program with code 1.
  /// </summary>
  /// <param name="spec">The options to print.</param>
  /// <param name="prog">The program name shown in the usage.</param>
  /// <exception cref="T:B2R2.FsOptParse.SpecError">Thrown when two options
  /// share a name.</exception>
  static member PrintUsage(spec, prog) =
    let usageFormatter =
      { new IUsageFormatter with
          member _.UsageForm = ""
          member _.UsagePreCallback() = () }
    OptParse.PrintUsage(spec, prog, usageFormatter, (fun () -> exit 1))

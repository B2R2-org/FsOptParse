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

/// Signals that the command-line arguments do not follow the spec, such as an
/// unknown option, a required option or an extra argument left out, or a
/// callback failing.
exception RuntimeError of Message: string

/// Signals that a help option is given, so that the caller can print the usage
/// and exit.
exception HelpRequested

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
  /// <param name="help">Whether the option asks for help, which makes a parse
  /// raise HelpRequested without calling the callback. False by
  /// default.</param>
  /// <param name="short">The short name, a dash and one character, such as
  /// <c>-v</c>; a missing dash is added. An option that is not a dummy needs a
  /// short name, a long name, or both.</param>
  /// <param name="long">The long name, two dashes and a word, such as
  /// <c>--verbose</c>; missing dashes are added.</param>
  /// <param name="dummy">Whether the option is a dummy, such as a blank line or
  /// a section title, which matches no argument. False by default; see also
  /// CmdOpt.Text.</param>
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

  static let printDescr (descr: 'Desc) = Console.WriteLine(string descr)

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

  let descrPrinter = defaultArg descrPrinter printDescr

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

  /// Tells whether the option asks for help.
  member _.Help with get(): bool = help

  /// Gets the short name, such as "-v", or "" when the option has none.
  member _.Short with get(): string = short

  /// Gets the long name, such as "--verbose", or "" when the option has none.
  member _.Long with get(): string = long

  /// Tells whether the option only prints its description as a line of the
  /// usage.
  member _.Dummy with get(): bool = dummy

  /// <summary>
  /// Creates a dummy, which only prints its description as a line of the
  /// usage, such as a blank line or a section title.
  /// </summary>
  /// <param name="descr">The line to print.</param>
  /// <param name="descrPrinter">The function that prints the line followed by
  /// a newline. By default, it writes the line as a string to stdout.</param>
  static member Text(descr: 'Desc, ?descrPrinter) =
    let printer = defaultArg descrPrinter printDescr
    CmdOpt<'Ctx, 'Desc>(descr, descrPrinter = printer, dummy = true)

  /// Prints the description of the option with its description printer.
  member _.PrintDesc() = descrPrinter descr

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

  let getOptSummary reqOpts =
    let sb = Text.StringBuilder()
    for reqopt: CmdOpt<_, _> in reqOpts do
      let extraArgs = getExtraArgString reqopt.Extra reqopt.Descr
      sb.Append $"{getOptName reqopt}{extraArgs} " |> ignore
    sb.Append("[opts...]").ToString().Trim()

  let getRequiredOpts spec =
    spec
    |> List.filter (fun (opt: CmdOpt<_, _>) -> opt.Required && not opt.Dummy)

  (* Fills in both placeholders in one pass, so that what one brings in is not
     taken for the other. *)
  let fillUsageForm (usageForm: string) prog summary =
    let fill (m: Match) = if m.Value = "%p" then prog else summary
    Regex.Replace(usageForm, "%[po]", MatchEvaluator fill)

  /// Prints the first line of the usage.
  let printSimpleUsage prog usageForm spec =
    let summary = getOptSummary (getRequiredOpts spec)
    Console.Write(fillUsageForm usageForm prog summary)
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

  let computeMaxWidth spec =
    spec |> List.map (getOptUsageString >> String.length) |> List.fold max 0

  let printFullUsage spec =
    let maxWidth = computeMaxWidth spec
    for opt: CmdOpt<_, _> in spec do
      if opt.Dummy then
        opt.PrintDesc()
      else
        let optstr = getOptUsageString opt
        Console.Write $"{optstr}{fillSpace maxWidth optstr}: "
        opt.PrintDesc()
    Console.WriteLine()

  /// Prints the whole usage.
  let showUsage prog usageForm spec =
    printSimpleUsage prog usageForm spec
    printFullUsage spec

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

  let raiseMissingRequired (reqNames: Set<string>) =
    let names = String.concat ", " reqNames
    raise <| RuntimeError $"Required options not given: {names}"

  let assertNotOption (arg: string) =
    if arg.Length > 1 && arg[0] = '-' then
      raise <| RuntimeError $"Unknown option {arg}"
    else
      ()

  let assertTakesValue extra (name: string) =
    if extra = 0 then raise <| RuntimeError $"{name} takes no argument"
    else ()

  let rec parse left spec args reqSet state =
    if Array.isEmpty args then
      if Set.isEmpty reqSet then List.rev left, state
      else raiseMissingRequired reqSet
    elif args[0] = "--" then
      let left = List.rev (List.ofArray args[1..]) @ left
      parse left spec [||] reqSet state
    else
      let args, left, reqSet, state = specLoop args reqSet left state spec
      parse left spec args reqSet state

  and specLoop args reqSet left state = function
    | [] ->
      assertNotOption args[0]
      args[1..], (args[0] :: left), reqSet, state
    | (opt: CmdOpt<_, _>) :: rest ->
      let m, args, reqSet, state =
        if opt.Dummy then false, args, reqSet, state
        else argMatch opt args reqSet state
      if m then args, left, reqSet, state
      else specLoop args reqSet left state rest

  and argMatch (opt: CmdOpt<_, _>) args reqSet state =
    let argNoMatch = (false, args, reqSet, state)
    let short, long = opt.Short, opt.Long
    let extra = opt.Extra
    if short = args[0] || long = args[0] then
      argMatchRet opt args reqSet extra state
    elif short.Length > 0
         && args[0].StartsWith(short, StringComparison.Ordinal)
         && extra > 0 then
      (* Short options can have extra argument without having a space char. *)
      let splittedArg = [| args[0][0..1]; args[0][2..] |]
      let args = Array.concat [ splittedArg; args[1..] ]
      argMatchRet opt args reqSet extra state
    elif args[0].Contains("=") then
      let splittedArg = args[0].Split([| '=' |], 2)
      if short = splittedArg.[0] || long = splittedArg.[0] then
        assertTakesValue extra splittedArg[0]
        let args = Array.concat [ splittedArg; args[1..] ]
        argMatchRet opt args reqSet extra state
      else
        argNoMatch
    else
      argNoMatch

  and argMatchRet opt args reqSet extra state =
    if (args.Length - extra) < 1 then
      raise <| RuntimeError $"Extra arg not given for {args[0]}"
    elif opt.Help then
      raise HelpRequested
    else
      let state' =
        try
          opt.Callback state args[1..extra]
        with e ->
          raise <| RuntimeError $"{args[0]}: {e.Message}"
      (true, args[(1 + extra)..], Set.remove (getOptName opt) reqSet, state')

/// Represents the command-line option parser.
type OptParse =

  /// <summary>
  /// Parses the command-line arguments by the spec, calling the callback of
  /// each option given, in order, to thread the state through. An argument
  /// that is not an option is left unmatched, and so is every argument after
  /// "--", which itself is dropped. An argument that starts with a dash is an
  /// option, unless it is a lone "-".
  /// </summary>
  /// <param name="spec">The options to parse by.</param>
  /// <param name="args">The arguments to parse, without the program
  /// name.</param>
  /// <param name="state">The state to start from.</param>
  /// <returns>The arguments that matched no option, in order, and the final
  /// state.</returns>
  /// <exception cref="T:B2R2.FsOptParse.SpecError">Thrown when two options
  /// share a name.</exception>
  /// <exception cref="T:B2R2.FsOptParse.RuntimeError">Thrown when the
  /// arguments do not follow the spec, such as an unknown option, or a
  /// callback fails.</exception>
  /// <exception cref="T:B2R2.FsOptParse.HelpRequested">Thrown when a help
  /// option is given.</exception>
  static member Parse(spec, args: string[], state) =
    checkSpec spec
    let reqNames = getRequiredOpts spec |> List.map getOptName |> Set.ofList
    parse [] spec args reqNames state

  /// <summary>
  /// Prints the usage of the spec to stdout. Exiting the program, if needed,
  /// is up to the caller.
  /// </summary>
  /// <param name="spec">The options to print.</param>
  /// <param name="prog">The program name shown in the usage.</param>
  /// <param name="usageForm">The form of the first line of the usage, where
  /// "%p" stands for the program name and "%o" for the required options
  /// followed by "[opts...]". It is "Usage: %p %o" by default.</param>
  /// <exception cref="T:B2R2.FsOptParse.SpecError">Thrown when two options
  /// share a name.</exception>
  static member PrintUsage(spec, prog, ?usageForm) =
    checkSpec spec
    showUsage prog (defaultArg usageForm "Usage: %p %o") spec

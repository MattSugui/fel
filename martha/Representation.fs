module Fonder.MurasakiUsagi.MarthaDotty.Representation

open System
open System.Globalization
open System.Text
 
// ------------------------------------------------------------------ source positions
 
/// Where a node came from in the original source. Line 0 means "synthesised".
type Pos = { Line: int; Column: int }
 
module Pos =
    let none = { Line = 0; Column = 0 }
    let make line column = { Line = line; Column = column }
 
// ------------------------------------------------------------------ types
 
/// Every value in the IR has one of these. Integer widths are in bytes (1, 2, 4, 8, 16),
/// which lines up with the VM's TypeLength.
type Ty =
    | TBool
    | TKleenean
    | TInt of bytes: int * signed: bool
    | THalf
    | TSingle
    | TDouble
    | TDecimal
    | TChar
    | TString
    | TUnit
    | TTuple of Ty list
    | TCollection of Ty
    /// One key and one value, as written `#[key, value]#`.
    | TPair of key: Ty * value: Ty
    /// A map: values found by key. A list of pairs is one, so iterating a map yields TPair.
    /// Keys are compared with `==`, so they are numbers, booleans, kleeneans, chars or strings.
    | TMap of key: Ty * value: Ty
    /// A type that only the host knows, such as a stream or an exception, identified by its name.
    /// The representation cannot look inside it; it can only be created by host functions,
    /// compared and passed around, which is all `hire`, `lock in` and `throw` need.
    | TNamed of name: string
    /// Placeholder after a type error, so lowering can carry on and report more than one.
    | TError
 
module Ty =
    let isInteger t = match t with TInt _ -> true | _ -> false
    let isFloat t = match t with THalf | TSingle | TDouble | TDecimal -> true | _ -> false
    let isNumeric t = isInteger t || isFloat t
    let isBooleanLike t = match t with TBool | TKleenean -> true | _ -> false
 
    /// Size in bytes when stored in the VM, if it has a fixed one.
    let byteSize t =
        match t with
        | TBool | TKleenean -> Some 1
        | TInt (b, _) -> Some b
        | THalf | TChar -> Some 2
        | TSingle -> Some 4
        | TDouble -> Some 8
        | TDecimal -> Some 16
        | _ -> None
 
    let name t =
        let rec go t =
            match t with
            | TBool -> "bool"
            | TKleenean -> "kleenean"
            | TInt (b, s) -> sprintf "%s%d" (if s then "i" else "u") (b * 8)
            | THalf -> "half"
            | TSingle -> "single"
            | TDouble -> "double"
            | TDecimal -> "decimal"
            | TChar -> "char"
            | TString -> "string"
            | TUnit -> "unit"
            | TTuple ts -> "(" + String.Join(", ", ts |> List.map go) + ")"
            | TCollection e -> "[" + go e + "]"
            | TPair (k, v) -> "#[" + go k + ", " + go v + "]#"
            | TMap (k, v) -> "[" + go k + " => " + go v + "]"
            | TNamed n -> n
            | TError -> "<error>"
        go t
 
// ------------------------------------------------------------------ symbols and constants
 
/// A resolved name. Identity is the Id, not the Name, so shadowing and renaming are safe.
type Symbol = { Id: int; Name: string; Type: Ty }
 
/// Three-valued logic: the language's yes / maybe / no.
type Tri =
    | No
    | Maybe
    | Yes
 
type ConstValue =
    | CBool of bool
    | CKleenean of Tri
    /// Any integer; the node's Ty says the width and signedness.
    | CInt of bigint
    /// Half, single and double literals; the node's Ty says which.
    | CFloat of double
    | CDecimal of decimal
    | CChar of char
    | CString of string
    | CUnit
 
// ------------------------------------------------------------------ operators
 
type UnaryOp =
    | Identity
    | Negate
    | Complement
    /// Logical negation. No source operator produces it; `until` loops lower to it.
    | LogicalNot
 
type BinaryOp =
    | Add
    | Sub
    | Mul
    | Div
    | Mod
    | Shl
    | Shr
    | BitAnd
    | BitOr
    | BitXor
    | Lt
    | Le
    | Gt
    | Ge
    | Eq
    | Ne
 
/// Short-circuiting operators. Kept apart from BinaryOp because the right side
/// may not be evaluated, and every backend has to realise that itself.
type LogicalOp =
    | AndAlso
    | OrElse
 
// ------------------------------------------------------------------ tree
 
/// An expression: what it is, what type it has, and where it came from.
type Expr =
    { Kind: ExprKind
      Type: Ty
      Pos: Pos }
 
and ExprKind =
    | Const of ConstValue
    | Local of Symbol
    | Unary of UnaryOp * Expr
    /// Arithmetic, bitwise and comparison. Both operands already have the same type;
    /// comparisons produce TBool.
    | Binary of BinaryOp * Expr * Expr
    | Logical of LogicalOp * Expr * Expr
    /// Condition, value if true, value if false.
    | Conditional of cond: Expr * whenTrue: Expr * whenFalse: Expr
    /// Explicit conversion of the operand to this node's Type. Lowering inserts these
    /// wherever the source relied on an implicit widening.
    | Convert of Expr
    /// Target, optional compound operator (`a += b` is Some Add), value.
    /// The target is an lvalue: Local, Index or TaggedIndex.
    | Assign of target: Expr * op: BinaryOp option * value: Expr
    | Invoke of callee: Expr * args: Expr list
    | Index of target: Expr * args: Expr list
    /// On a map, the tag is a key (already converted to the map's key type) and this reads the
    /// value stored under it; as an lvalue it stores one. The result is the map's value type.
    | TaggedIndex of target: Expr * tag: Expr
    | Tuple of Expr list
    | Collection of Expr list
    /// `#[key, value]#` on its own.
    | Pair of key: Expr * value: Expr
    /// A list of pairs: keys and values already share one type each across the entries.
    /// Later entries replace earlier ones with an equal key.
    | MapLiteral of entries: (Expr * Expr) list
    /// Left behind where lowering failed, so the rest of the tree is still usable.
    | ErrorExpr
 
/// What a `catch`, `on`, `throw` or `whenever` points at.
type ErrorKind =
    /// An exception type, by name, as written (possibly dotted).
    | ExceptionNamed of name: string
    /// A runtime error of the machine, by its number (`catch 19:` is division by zero).
    | RuntimeErrorNumber of number: int

/// What an `open` statement opens its stream for.
type StreamMode =
    | Reading
    | Writing

/// What a `whenever` statement does when the error happens.
type WheneverAction =
    /// Throw it back up. The whole method behaves as if wrapped in a try.
    | Bubble
    /// Close the method, as `Bubble` does but without rethrowing.
    | ExitMethod
    /// Carry on with the next statement, as if every statement had its own try.
    | ResumeNext

type Stmt =
    { SKind: StmtKind
      SPos: Pos }
 
and StmtKind =
    | ExprStmt of Expr
    /// Introduces a symbol, optionally initialised. (The parser has no declarations yet.)
    | Declare of Symbol * Expr option
    /// `elseif` and `elseunless` are a nested If inside the else block; `unless x` is `If (not x)`.
    | If of cond: Expr * thenBlock: Block * elseBlock: Block option
    /// Tests before each pass: `while x:` and (negated) `until x:`.
    | While of cond: Expr * body: Block
    /// Runs once, then tests: `do: ... loop while x;` and (negated) `... loop until x;`.
    | DoWhile of body: Block * cond: Expr
    /// Unconditional: `do: ... loop;`. Runs until something breaks out of it.
    | Loop of body: Block
    /// A bare `begin: ... end;` block.
    | BlockStmt of Block
    /// Evaluates the subject once, then runs the body of the first case that matches it, if any,
    /// else the otherwise block. Control never falls through into the next case.
    | Switch of subject: Expr * cases: SwitchCase list * otherwise: Block option
    /// Counting loop. The counter is set to `start` first (if there is one), then each pass runs
    /// while it has not gone past `limit` (inclusive): `counter <= limit` when ascending,
    /// `counter >= limit` when descending. After each pass the counter moves by `step` (1 if
    /// there is none) in the direction of the loop. A constant negative step has already been
    /// folded into `descending` by lowering; a step that is only known at runtime is trusted to
    /// be positive. The counter is a Declare in front of the loop when the loop made it up.
    | For of counter: Symbol * start: Expr option * limit: Expr * step: Expr option * descending: bool * body: Block
    /// Runs the body once for every element of the collection (or character of the string),
    /// with `item` holding it. Elements convert implicitly to the type of `item`.
    | ForEach of item: Symbol * source: Expr * body: Block
    /// Runs the body once for every entry of a map, with `key` and `value` holding its parts.
    /// Both convert implicitly to the types of their symbols. The map is not changed meanwhile.
    | ForEachEntry of key: Symbol * value: Symbol * source: Expr * body: Block
    /// Runs the body; if it throws something a catch clause names (the first that does, and whose
    /// filter, if any, is true), runs that clause; the cleanup block runs last whatever happened.
    | Try of body: Block * catches: CatchClause list * cleanup: Block option
    /// Evaluates the initialiser, runs the body with the symbol bound to the result, then disposes it.
    | Hire of symbol: Symbol * init: Expr * body: Block
    /// Opens a stream on the path for the length of the body.
    | Open of path: Expr * mode: StreamMode * body: Block
    /// Holds a mutex on the target for the length of the body.
    | Lock of target: Expr * body: Block
    /// Throws. The message and the collection that fills its placeholders are optional.
    | Throw of ThrowTarget * message: Expr option * values: Expr option
    /// Visual Basic-style error handling for what follows. See `WheneverAction`.
    | Whenever of ErrorKind * WheneverAction
    /// A place `Goto` can jump to. Unique in a program.
    | Label of name: string
    | Goto of GotoTarget
    /// Leaves the innermost enclosing loop, switch, try, hire, open, lock or bare block.
    /// (Never an `If`.) Source: `exit;`.
    | Break
    /// Skips to the next pass of the innermost enclosing loop.
    | Continue
    /// Drops into the shell or machine code monitor. Source: `pause;`.
    | Pause
    /// Ends execution altogether. Source: a lone `end;`.
    | Halt
    | ErrorStmt

and Block = Stmt list

/// One arm of a `Switch`. At least one of the value and the guard is there: `case v:`,
/// `case v when g:` or `case when g:`.
and SwitchCase =
    { CaseValue: Expr option
      CaseGuard: Expr option
      CaseBody: Block }

/// One arm of a `Try`.
and CatchClause =
    {
      /// What it catches.
      Catches: ErrorKind
      /// The contextual items (`message`, `trace`) the body can use. Empty for `on`, which drops them.
      Context: Symbol list
      /// The `as` condition, if any; it can use the context.
      Filter: Expr option
      /// What runs when this clause catches something.
      Handler: Block
    }

and ThrowTarget =
    /// A bare `throw;`, which throws the exception of the enclosing catch again.
    | Rethrow
    /// Throws a new exception of this type (or runtime error), as in `throw some X;` and `throw 19;`.
    | Raise of ErrorKind
    /// Throws an exception object that already exists.
    | RaiseValue of Expr

and GotoTarget =
    | ToLabel of name: string
    /// `goto case v;`: jumps to the case of the enclosing switch that has this value.
    | ToCase of Expr
    /// `goto otherwise;`
    | ToOtherwise
 
type Program =
    { Body: Block
      Symbols: Symbol list }
 
// ------------------------------------------------------------------ builders
 
module Expr =
    let make kind ty pos = { Kind = kind; Type = ty; Pos = pos }
 
    let constant value ty pos = make (Const value) ty pos
    let boolean b pos = constant (CBool b) TBool pos
    let unary op operand ty pos = make (Unary(op, operand)) ty pos
    let binary op l r ty pos = make (Binary(op, l, r)) ty pos
    let convert operand ty pos = make (Convert operand) ty pos
    let error pos = make ErrorExpr TError pos
 
    /// `until x` -> `not x`
    let negate cond = unary LogicalNot cond TBool cond.Pos
 
module Stmt =
    let make kind pos = { SKind = kind; SPos = pos }
 
// ------------------------------------------------------------------ printer
 
/// Indented dump of the IR. Handy for debugging and as a golden-file test format.
module Printer =
    let unarySymbol op =
        match op with
        | Identity -> "+"
        | Negate -> "-"
        | Complement -> "~"
        | LogicalNot -> "not"
 
    let binarySymbol op =
        match op with
        | Add -> "+"
        | Sub -> "-"
        | Mul -> "*"
        | Div -> "/"
        | Mod -> "%"
        | Shl -> "<<"
        | Shr -> ">>"
        | BitAnd -> "&"
        | BitOr -> "|"
        | BitXor -> "^"
        | Lt -> "<"
        | Le -> "<="
        | Gt -> ">"
        | Ge -> ">="
        | Eq -> "=="
        | Ne -> "!="
 
    let logicalSymbol op =
        match op with
        | AndAlso -> "&&"
        | OrElse -> "||"
 
    let constText c =
        match c with
        | CBool b -> if b then "true" else "false"
        | CKleenean t -> (match t with No -> "no" | Maybe -> "maybe" | Yes -> "yes")
        | CInt n -> n.ToString(CultureInfo.InvariantCulture)
        | CFloat f -> f.ToString("R", CultureInfo.InvariantCulture)
        | CDecimal d -> d.ToString(CultureInfo.InvariantCulture)
        | CChar ch -> sprintf "'%c'" ch
        | CString s -> "\"" + s + "\""
        | CUnit -> "()"
 
    let errorKindText kind =
        match kind with
        | ExceptionNamed name -> name
        | RuntimeErrorNumber n -> sprintf "runtime error %d" n

    let private line (sb: StringBuilder) depth (text: string) =
        sb.Append(' ', depth * 2).AppendLine(text) |> ignore
 
    let rec private pExpr sb depth (e: Expr) =
        let head label = line sb depth (sprintf "%s : %s" label (Ty.name e.Type))
        let kids = List.iter (pExpr sb (depth + 1))
        match e.Kind with
        | Const c -> head ("Const " + constText c)
        | Local s -> head (sprintf "Local %s#%d" s.Name s.Id)
        | Unary (op, x) -> head ("Unary " + unarySymbol op); kids [ x ]
        | Binary (op, l, r) -> head ("Binary " + binarySymbol op); kids [ l; r ]
        | Logical (op, l, r) -> head ("Logical " + logicalSymbol op); kids [ l; r ]
        | Conditional (c, a, b) -> head "Conditional"; kids [ c; a; b ]
        | Convert x -> head "Convert"; kids [ x ]
        | Assign (t, op, v) ->
            let sym = match op with Some o -> binarySymbol o + "=" | None -> "="
            head ("Assign " + sym); kids [ t; v ]
        | Invoke (f, args) -> head "Invoke"; kids (f :: args)
        | Index (t, args) -> head "Index"; kids (t :: args)
        | TaggedIndex (t, tag) -> head "TaggedIndex"; kids [ t; tag ]
        | Tuple items -> head "Tuple"; kids items
        | Collection items -> head "Collection"; kids items
        | Pair (k, v) -> head "Pair"; kids [ k; v ]
        | MapLiteral entries ->
            head "MapLiteral"
            for (k, v) in entries do
                line sb (depth + 1) "entry"
                pExpr sb (depth + 2) k
                pExpr sb (depth + 2) v
        | ErrorExpr -> head "ERROR"
 
    and private pBlock sb depth label (b: Block) =
        line sb depth label
        List.iter (pStmt sb (depth + 1)) b
 
    and private pStmt sb depth (s: Stmt) =
        match s.SKind with
        | ExprStmt e -> line sb depth "ExprStmt"; pExpr sb (depth + 1) e
        | Declare (sym, init) ->
            line sb depth (sprintf "Declare %s#%d : %s" sym.Name sym.Id (Ty.name sym.Type))
            init |> Option.iter (pExpr sb (depth + 1))
        | If (c, t, e) ->
            line sb depth "If"
            pExpr sb (depth + 1) c
            pBlock sb (depth + 1) "then" t
            e |> Option.iter (pBlock sb (depth + 1) "else")
        | While (c, body) ->
            line sb depth "While"
            pExpr sb (depth + 1) c
            pBlock sb (depth + 1) "body" body
        | DoWhile (body, c) ->
            line sb depth "DoWhile"
            pBlock sb (depth + 1) "body" body
            pExpr sb (depth + 1) c
        | Loop body -> pBlock sb depth "Loop" body
        | BlockStmt b -> pBlock sb depth "Block" b
        | Switch (subject, cases, otherwise) ->
            line sb depth "Switch"
            pExpr sb (depth + 1) subject
            for c in cases do
                line sb (depth + 1) "case"
                c.CaseValue |> Option.iter (pExpr sb (depth + 2))
                (match c.CaseGuard with
                 | Some g ->
                     line sb (depth + 2) "when"
                     pExpr sb (depth + 3) g
                 | None -> ())
                pBlock sb (depth + 2) "body" c.CaseBody
            otherwise |> Option.iter (pBlock sb (depth + 1) "otherwise")
        | For (counter, start, limit, step, descending, body) ->
            line sb depth (sprintf "For %s#%d : %s %s" counter.Name counter.Id (Ty.name counter.Type) (if descending then "descending" else "ascending"))
            start |> Option.iter (fun e -> line sb (depth + 1) "from"; pExpr sb (depth + 2) e)
            line sb (depth + 1) "to"
            pExpr sb (depth + 2) limit
            step |> Option.iter (fun e -> line sb (depth + 1) "step"; pExpr sb (depth + 2) e)
            pBlock sb (depth + 1) "body" body
        | ForEach (item, source, body) ->
            line sb depth (sprintf "ForEach %s#%d : %s" item.Name item.Id (Ty.name item.Type))
            pExpr sb (depth + 1) source
            pBlock sb (depth + 1) "body" body
        | ForEachEntry (key, value, source, body) ->
            line sb depth (sprintf "ForEachEntry %s#%d : %s => %s#%d : %s" key.Name key.Id (Ty.name key.Type) value.Name value.Id (Ty.name value.Type))
            pExpr sb (depth + 1) source
            pBlock sb (depth + 1) "body" body
        | Try (body, catches, cleanup) ->
            line sb depth "Try"
            pBlock sb (depth + 1) "body" body
            for c in catches do
                line sb (depth + 1) ("catch " + errorKindText c.Catches)
                for sym in c.Context do
                    line sb (depth + 2) (sprintf "context %s#%d : %s" sym.Name sym.Id (Ty.name sym.Type))
                c.Filter |> Option.iter (fun e -> line sb (depth + 2) "as"; pExpr sb (depth + 3) e)
                pBlock sb (depth + 2) "handler" c.Handler
            cleanup |> Option.iter (pBlock sb (depth + 1) "finally")
        | Hire (sym, init, body) ->
            line sb depth (sprintf "Hire %s#%d : %s" sym.Name sym.Id (Ty.name sym.Type))
            pExpr sb (depth + 1) init
            pBlock sb (depth + 1) "body" body
        | Open (path, mode, body) ->
            line sb depth (sprintf "Open for %s" (match mode with Reading -> "reading" | Writing -> "writing"))
            pExpr sb (depth + 1) path
            pBlock sb (depth + 1) "body" body
        | Lock (target, body) ->
            line sb depth "Lock"
            pExpr sb (depth + 1) target
            pBlock sb (depth + 1) "body" body
        | Throw (target, message, values) ->
            (match target with
             | Rethrow -> line sb depth "Throw (again)"
             | Raise kind -> line sb depth ("Throw " + errorKindText kind)
             | RaiseValue e ->
                 line sb depth "Throw"
                 pExpr sb (depth + 1) e)
            message |> Option.iter (fun e -> line sb (depth + 1) "message"; pExpr sb (depth + 2) e)
            values |> Option.iter (fun e -> line sb (depth + 1) "with"; pExpr sb (depth + 2) e)
        | Whenever (kind, action) ->
            let what = match action with Bubble -> "bubble" | ExitMethod -> "exit" | ResumeNext -> "resume"
            line sb depth (sprintf "Whenever %s %s" (errorKindText kind) what)
        | Label name -> line sb depth ("Label " + name)
        | Goto target ->
            (match target with
             | ToLabel name -> line sb depth ("Goto " + name)
             | ToCase e ->
                 line sb depth "Goto case"
                 pExpr sb (depth + 1) e
             | ToOtherwise -> line sb depth "Goto otherwise")
        | Break -> line sb depth "Break"
        | Continue -> line sb depth "Continue"
        | Pause -> line sb depth "Pause"
        | Halt -> line sb depth "Halt"
        | ErrorStmt -> line sb depth "ERROR"
 
    let expr (e: Expr) =
        let sb = StringBuilder()
        pExpr sb 0 e
        sb.ToString()
 
    let program (p: Program) =
        let sb = StringBuilder()
        pBlock sb 0 "Program" p.Body
        sb.ToString()
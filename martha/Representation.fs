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
    | TaggedIndex of target: Expr * tag: Expr
    | Tuple of Expr list
    | Collection of Expr list
    /// Left behind where lowering failed, so the rest of the tree is still usable.
    | ErrorExpr
 
type Stmt =
    { SKind: StmtKind
      SPos: Pos }
 
and StmtKind =
    | ExprStmt of Expr
    /// Introduces a symbol, optionally initialised. (The parser has no declarations yet.)
    | Declare of Symbol * Expr option
    /// `elif` is a nested If inside the else block.
    | If of cond: Expr * thenBlock: Block * elseBlock: Block option
    /// Tests before each pass: `while x:` and (negated) `until x:`.
    | While of cond: Expr * body: Block
    /// Runs once, then tests: `do: ... loop while x;` and (negated) `... loop until x;`.
    | DoWhile of body: Block * cond: Expr
    /// Unconditional: `do: ... loop;`. Runs until something breaks out of it.
    | Loop of body: Block
    /// A bare `begin: ... end;` block.
    | BlockStmt of Block
    | ErrorStmt
 
and Block = Stmt list
 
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
        | ErrorStmt -> line sb depth "ERROR"
 
    let expr (e: Expr) =
        let sb = StringBuilder()
        pExpr sb 0 e
        sb.ToString()
 
    let program (p: Program) =
        let sb = StringBuilder()
        pBlock sb 0 "Program" p.Body
        sb.ToString()
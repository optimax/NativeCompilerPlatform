unit System.RegularExpressions;

{ Delphi's System.RegularExpressions (TO-DO-PAS "Native Pascal: System.RegularExpressions"): TRegEx, TMatch, TGroup,
  TGroupCollection and TMatchCollection over a backtracking engine of the syntax of PCRE, which Delphi's wraps. The
  pattern is parsed to a tree, the tree compiled to a program, and the program run by a machine that keeps its choices
  and the captures it changed on a stack of its own on the heap, so that no pattern overflows the processor's stack.
  Positions and lengths count UTF-16 code units from 1, as Delphi's strings do; a surrogate pair is one character to
  ., to a class and to a quantifier. Written for Native Pascal: nothing in it is copied from Delphi's run-time library
  or from PCRE. }

interface

uses
  System.SysUtils, System.Variants;

type
  ERegularExpressionError = class(Exception);

  TRegExOption = (roNone, roIgnoreCase, roMultiLine, roExplicitCapture, roCompiled, roSingleLine, roIgnorePatternSpace,
    roNotEmpty);
  TRegExOptions = set of TRegExOption;

  { The compiled expression, an interface of the unit's own, which Delphi's does not have: what TRegEx, TMatch and
    TGroupCollection share. Search fills Slots with each group's start and end (-1 where it did not take part). }
  IRegExEngine = interface
    function GroupCount: Integer;
    function GroupNumber(const Name: string): Integer;
    function Search(const Input: string; StartPos, Limit: Integer; var Slots: TArray<Integer>): Boolean;
  end;

  TGroup = record
  private
    FIndex: Integer;
    FLength: Integer;
    FSuccess: Boolean;
    FValue: string;
  public
    property Index: Integer read FIndex;
    property Length: Integer read FLength;
    property Success: Boolean read FSuccess;
    property Value: string read FValue;
  end;

  TGroupCollectionEnumerator = record
  private
    FList: TArray<TGroup>;
    FIndex: Integer;
  public
    function GetCurrent: TGroup;
    function MoveNext: Boolean;
    property Current: TGroup read GetCurrent;
  end;

  TGroupCollection = record
  private
    FList: TArray<TGroup>;
    FEngine: IRegExEngine;
    function GetCount: Integer;
    function GetItem(const Index: Variant): TGroup;
  public
    function GetEnumerator: TGroupCollectionEnumerator;
    property Count: Integer read GetCount;
    property Item[const Index: Variant]: TGroup read GetItem; default;
  end;

  TMatch = record
  private
    FGroups: TGroupCollection;
    FInput: string;
    FNext: Integer;
    FLimit: Integer;
    function GetIndex: Integer;
    function GetLength: Integer;
    function GetSuccess: Boolean;
    function GetValue: string;
  public
    function NextMatch: TMatch;
    function Result(const Pattern: string): string;
    property Groups: TGroupCollection read FGroups;
    property Index: Integer read GetIndex;
    property Length: Integer read GetLength;
    property Success: Boolean read GetSuccess;
    property Value: string read GetValue;
  end;

  TMatchCollectionEnumerator = record
  private
    FList: TArray<TMatch>;
    FIndex: Integer;
  public
    function GetCurrent: TMatch;
    function MoveNext: Boolean;
    property Current: TMatch read GetCurrent;
  end;

  TMatchCollection = record
  private
    FList: TArray<TMatch>;
    function GetCount: Integer;
    function GetItem(Index: Integer): TMatch;
  public
    function GetEnumerator: TMatchCollectionEnumerator;
    property Count: Integer read GetCount;
    property Item[Index: Integer]: TMatch read GetItem; default;
  end;

  TMatchEvaluator = function(const Match: TMatch): string of object;

  TRegEx = record
  private
    FEngine: IRegExEngine;
    function Search(const Input: string; StartPos, Limit: Integer): TMatch;
  public
    constructor Create(const Pattern: string); overload;
    constructor Create(const Pattern: string; Options: TRegExOptions); overload;
    function IsMatch(const Input: string): Boolean; overload;
    function IsMatch(const Input: string; StartPos: Integer): Boolean; overload;
    class function IsMatch(const Input, Pattern: string): Boolean; overload; static;
    class function IsMatch(const Input, Pattern: string; Options: TRegExOptions): Boolean; overload; static;
    class function Escape(const Str: string; UseWildCards: Boolean = False): string; static;
    function Match(const Input: string): TMatch; overload;
    function Match(const Input: string; StartPos: Integer): TMatch; overload;
    function Match(const Input: string; StartPos, Length: Integer): TMatch; overload;
    class function Match(const Input, Pattern: string): TMatch; overload; static;
    class function Match(const Input, Pattern: string; Options: TRegExOptions): TMatch; overload; static;
    function Matches(const Input: string): TMatchCollection; overload;
    function Matches(const Input: string; StartPos: Integer): TMatchCollection; overload;
    class function Matches(const Input, Pattern: string): TMatchCollection; overload; static;
    class function Matches(const Input, Pattern: string; Options: TRegExOptions): TMatchCollection; overload; static;
    function Replace(const Input, Replacement: string): string; overload;
    function Replace(const Input: string; Evaluator: TMatchEvaluator): string; overload;
    function Replace(const Input, Replacement: string; Count: Integer): string; overload;
    function Replace(const Input: string; Evaluator: TMatchEvaluator; Count: Integer): string; overload;
    class function Replace(const Input, Pattern, Replacement: string): string; overload; static;
    class function Replace(const Input, Pattern: string; Evaluator: TMatchEvaluator): string; overload; static;
    class function Replace(const Input, Pattern, Replacement: string; Options: TRegExOptions): string; overload; static;
    class function Replace(const Input, Pattern: string; Evaluator: TMatchEvaluator; Options: TRegExOptions): string; overload; static;
    function Split(const Input: string): TArray<string>; overload;
    function Split(const Input: string; Count: Integer): TArray<string>; overload;
    function Split(const Input: string; Count, StartPos: Integer): TArray<string>; overload;
    class function Split(const Input, Pattern: string): TArray<string>; overload; static;
    class function Split(const Input, Pattern: string; Options: TRegExOptions): TArray<string>; overload; static;
  end;

implementation

uses
  System.Character;

const
  SRegExMissingExpression = 'A regular expression specified in RegEx is required';
  SRegExExpressionError = 'Error in regular expression at offset %d: %s';
  SRegExIndexOutOfBounds = 'Index out of bounds (%d)';
  SRegExInvalidGroupName = 'Invalid group name (%s)';
  SRegExInvalidIndexType = 'Invalid index type';
  SRegExMatchLimit = 'The match limit was exceeded';
  MaxBacktracks = 10000000;
  MaxRepeat = 65535;
  MaxProgram = 1000000;

type
  TFlag = (fIgnoreCase, fMultiLine, fDotAll, fExtended, fExplicit, fUngreedy);
  TFlags = set of TFlag;

  TAssertKind = (akLineStart, akLineEnd, akMultiLineStart, akMultiLineEnd, akTextStart, akTextEnd, akTextEndNewLine,
    akWordBoundary, akNotWordBoundary, akSearchStart);

  TCategorySet = set of TUnicodeCategory;

  TCodeRange = record
    Low, High: Integer;
  end;

  { A class's item: a set of ranges, or of Unicode categories, either negated. }
  TClassItem = record
    Categorized: Boolean;
    Negated: Boolean;
    Ranges: TArray<TCodeRange>;
    Categories: TCategorySet;
  end;

  TCharClass = record
    Negated: Boolean;
    IgnoreCase: Boolean;
    Items: TArray<TClassItem>;
  end;

  TNodeKind = (nkEmpty, nkChar, nkAny, nkClass, nkAssert, nkConcat, nkAlternation, nkGroup, nkRepeat, nkBackref, nkLook,
    nkAtomic);

  TNode = class
    Kind: TNodeKind;
    Code: Integer;
    IgnoreCase: Boolean;
    DotAll: Boolean;
    ClassIndex: Integer;
    Assert: TAssertKind;
    Children: TArray<TNode>;
    Group: Integer;
    GroupName: string;
    Offset: Integer;
    Min, Max: Integer;
    Lazy, Possessive: Boolean;
    Behind, Negative: Boolean;
    procedure Add(Child: TNode);
  end;

  TOp = (opChar, opCharFold, opAny, opAnyNoNewLine, opClass, opAssert, opSave, opJump, opSplit, opBackref, opLook,
    opAtomic, opMark, opCheck, opPosition, opSucceed, opMatch);

  TInstr = record
    Op: TOp;
    A, B, C, D, E: Integer;
  end;

  TFrameKind = (fkBranch, fkSlot, fkRegister);

  TFrame = record
    Kind: TFrameKind;
    A, B: Integer;
  end;

  { The pattern's tree: groups numbered in the order of their opening parentheses, names resolved at the end. }
  TParser = class
  private
    FPattern: string;
    FIndex: Integer;
    FNodes: TArray<TNode>;
    FNodeCount: Integer;
    FGroupCount: Integer;
    FNames: TArray<string>;
    FNameGroups: TArray<Integer>;
    FBackrefs: TArray<TNode>;
    procedure Error(const Text: string);
    function NewNode(Kind: TNodeKind): TNode;
    function AtEnd: Boolean;
    function Peek: Char;
    procedure SkipExtended(const Flags: TFlags);
    function AddClass(const Cls: TCharClass): Integer;
    function ParseAlternation(var Flags: TFlags): TNode;
    function ParseConcat(var Flags: TFlags): TNode;
    function ParseQuantifier(Atom: TNode; const Flags: TFlags): TNode;
    function ParseAtom(var Flags: TFlags): TNode;
    function ParseGroup(var Flags: TFlags): TNode;
    function ParseClass(const Flags: TFlags): TNode;
    function ParseEscape(const Flags: TFlags): TNode;
    function ReadCharEscape(InClass: Boolean): Integer;
    function ReadClassEscape(C: Char; out Item: TClassItem): Boolean;
    function ReadProperty(Negated: Boolean): TClassItem;
    function ReadName(Terminator: Char): string;
    function ReadCode: Integer;
    function CharNode(Code: Integer; const Flags: TFlags): TNode;
  public
    Classes: TArray<TCharClass>;
    constructor Create(const Pattern: string);
    destructor Destroy; override;
    function Parse(Flags: TFlags): TNode;
    property GroupCount: Integer read FGroupCount;
    property Names: TArray<string> read FNames;
    property NameGroups: TArray<Integer> read FNameGroups;
  end;

  TRegExEngine = class(TInterfacedObject, IRegExEngine)
  private
    FProgram: TArray<TInstr>;
    FCount: Integer;
    FClasses: TArray<TCharClass>;
    FGroupCount: Integer;
    FNames: TArray<string>;
    FNameGroups: TArray<Integer>;
    FRegisterCount: Integer;
    FNotEmpty: Boolean;
    FAnchored: Boolean;
    FInput: string;
    FEnd: Integer;
    FSearchStart: Integer;
    FMatchStart: Integer;
    FSlots: TArray<Integer>;
    FRegisters: TArray<Integer>;
    FStack: TArray<TFrame>;
    FTop: Integer;
    FBacktracks: Integer;
    function Emit(Op: TOp; A: Integer = 0; B: Integer = 0): Integer;
    procedure Compile(Node: TNode);
    procedure CompileRepeat(Node: TNode);
    procedure Push(Kind: TFrameKind; A, B: Integer);
    function Backtrack(Base: Integer; var PC, Pos: Integer): Boolean;
    procedure Unwind(Mark: Integer);
    procedure CutBranches(Mark: Integer);
    function CodeAt(Pos: Integer; out Len: Integer): Integer;
    function IsWordAt(Pos: Integer): Boolean;
    function AssertHolds(Kind: TAssertKind; Pos: Integer): Boolean;
    function ClassMatches(const Cls: TCharClass; Code: Integer): Boolean;
    function Run(PC, Pos: Integer; out EndPos: Integer): Boolean;
  public
    constructor Create(const Pattern: string; Options: TRegExOptions);
    function GroupCount: Integer;
    function GroupNumber(const Name: string): Integer;
    function Search(const Input: string; StartPos, Limit: Integer; var Slots: TArray<Integer>): Boolean;
  end;

{ Characters }

function LowerCode(Code: Integer): Integer;
begin
  if Code <= $FFFF then
    Result := Ord(Char(Code).ToLower)
  else
    Result := Code;
end;

function UpperCode(Code: Integer): Integer;
begin
  if Code <= $FFFF then
    Result := Ord(Char(Code).ToUpper)
  else
    Result := Code;
end;

function CategoryOf(Code: Integer): TUnicodeCategory;
begin
  Result := Char.GetUnicodeCategory(UCS4Char(Code));
end;

function IsWordCode(Code: Integer): Boolean;
begin
  Result := ((Code >= Ord('A')) and (Code <= Ord('Z'))) or ((Code >= Ord('a')) and (Code <= Ord('z')))
    or ((Code >= Ord('0')) and (Code <= Ord('9'))) or (Code = Ord('_'));
end;

function Range(Low, High: Integer): TCodeRange;
begin
  Result.Low := Low;
  Result.High := High;
end;

function RangeItem(const Ranges: array of TCodeRange; Negated: Boolean): TClassItem;
var
  I: Integer;
begin
  Result.Categorized := False;
  Result.Negated := Negated;
  Result.Categories := [];
  SetLength(Result.Ranges, System.Length(Ranges));
  for I := 0 to High(Ranges) do
    Result.Ranges[I] := Ranges[I];
end;

{ \d, \w, \s, \h and \v (ASCII's digits, word characters and white space, as PCRE has them without Unicode
  properties; Unicode's horizontal and vertical spaces), negated for their capital letters. }
function EscapeItem(C: Char; out Item: TClassItem): Boolean;
begin
  Result := True;
  case C of
    'd', 'D': Item := RangeItem([Range(Ord('0'), Ord('9'))], C = 'D');
    'w', 'W': Item := RangeItem([Range(Ord('0'), Ord('9')), Range(Ord('A'), Ord('Z')), Range(Ord('_'), Ord('_')),
      Range(Ord('a'), Ord('z'))], C = 'W');
    's', 'S': Item := RangeItem([Range(9, 13), Range(32, 32)], C = 'S');
    'h', 'H': Item := RangeItem([Range(9, 9), Range(32, 32), Range($A0, $A0), Range($1680, $1680), Range($180E, $180E),
      Range($2000, $200A), Range($202F, $202F), Range($205F, $205F), Range($3000, $3000)], C = 'H');
    'v', 'V': Item := RangeItem([Range(10, 13), Range($85, $85), Range($2028, $2029)], C = 'V');
  else
    Result := False;
  end;
end;

{ POSIX's classes in brackets, of ASCII. }
function PosixItem(const Name: string; Negated: Boolean; out Item: TClassItem): Boolean;
begin
  Result := True;
  if Name = 'alpha' then
    Item := RangeItem([Range(Ord('A'), Ord('Z')), Range(Ord('a'), Ord('z'))], Negated)
  else if Name = 'digit' then
    Item := RangeItem([Range(Ord('0'), Ord('9'))], Negated)
  else if Name = 'alnum' then
    Item := RangeItem([Range(Ord('0'), Ord('9')), Range(Ord('A'), Ord('Z')), Range(Ord('a'), Ord('z'))], Negated)
  else if Name = 'upper' then
    Item := RangeItem([Range(Ord('A'), Ord('Z'))], Negated)
  else if Name = 'lower' then
    Item := RangeItem([Range(Ord('a'), Ord('z'))], Negated)
  else if Name = 'space' then
    Item := RangeItem([Range(9, 13), Range(32, 32)], Negated)
  else if Name = 'blank' then
    Item := RangeItem([Range(9, 9), Range(32, 32)], Negated)
  else if Name = 'punct' then
    Item := RangeItem([Range(33, 47), Range(58, 64), Range(91, 96), Range(123, 126)], Negated)
  else if Name = 'print' then
    Item := RangeItem([Range(32, 126)], Negated)
  else if Name = 'graph' then
    Item := RangeItem([Range(33, 126)], Negated)
  else if Name = 'cntrl' then
    Item := RangeItem([Range(0, 31), Range(127, 127)], Negated)
  else if Name = 'xdigit' then
    Item := RangeItem([Range(Ord('0'), Ord('9')), Range(Ord('A'), Ord('F')), Range(Ord('a'), Ord('f'))], Negated)
  else if Name = 'word' then
    Item := RangeItem([Range(Ord('0'), Ord('9')), Range(Ord('A'), Ord('Z')), Range(Ord('_'), Ord('_')),
      Range(Ord('a'), Ord('z'))], Negated)
  else if Name = 'ascii' then
    Item := RangeItem([Range(0, 127)], Negated)
  else
    Result := False;
end;

{ Unicode's general categories by their names, as \p takes them. }
function CategoriesOf(const Name: string; out Categories: TCategorySet): Boolean;
begin
  Result := True;
  if Name = 'L' then
    Categories := [TUnicodeCategory.ucUppercaseLetter, TUnicodeCategory.ucLowercaseLetter,
      TUnicodeCategory.ucTitlecaseLetter, TUnicodeCategory.ucModifierLetter, TUnicodeCategory.ucOtherLetter]
  else if Name = 'L&' then
    Categories := [TUnicodeCategory.ucUppercaseLetter, TUnicodeCategory.ucLowercaseLetter,
      TUnicodeCategory.ucTitlecaseLetter]
  else if Name = 'Lu' then
    Categories := [TUnicodeCategory.ucUppercaseLetter]
  else if Name = 'Ll' then
    Categories := [TUnicodeCategory.ucLowercaseLetter]
  else if Name = 'Lt' then
    Categories := [TUnicodeCategory.ucTitlecaseLetter]
  else if Name = 'Lm' then
    Categories := [TUnicodeCategory.ucModifierLetter]
  else if Name = 'Lo' then
    Categories := [TUnicodeCategory.ucOtherLetter]
  else if Name = 'M' then
    Categories := [TUnicodeCategory.ucNonSpacingMark, TUnicodeCategory.ucCombiningMark,
      TUnicodeCategory.ucEnclosingMark]
  else if Name = 'Mn' then
    Categories := [TUnicodeCategory.ucNonSpacingMark]
  else if Name = 'Mc' then
    Categories := [TUnicodeCategory.ucCombiningMark]
  else if Name = 'Me' then
    Categories := [TUnicodeCategory.ucEnclosingMark]
  else if Name = 'N' then
    Categories := [TUnicodeCategory.ucDecimalNumber, TUnicodeCategory.ucLetterNumber,
      TUnicodeCategory.ucOtherNumber]
  else if Name = 'Nd' then
    Categories := [TUnicodeCategory.ucDecimalNumber]
  else if Name = 'Nl' then
    Categories := [TUnicodeCategory.ucLetterNumber]
  else if Name = 'No' then
    Categories := [TUnicodeCategory.ucOtherNumber]
  else if Name = 'P' then
    Categories := [TUnicodeCategory.ucConnectPunctuation, TUnicodeCategory.ucDashPunctuation,
      TUnicodeCategory.ucOpenPunctuation, TUnicodeCategory.ucClosePunctuation, TUnicodeCategory.ucInitialPunctuation,
      TUnicodeCategory.ucFinalPunctuation, TUnicodeCategory.ucOtherPunctuation]
  else if Name = 'Pc' then
    Categories := [TUnicodeCategory.ucConnectPunctuation]
  else if Name = 'Pd' then
    Categories := [TUnicodeCategory.ucDashPunctuation]
  else if Name = 'Ps' then
    Categories := [TUnicodeCategory.ucOpenPunctuation]
  else if Name = 'Pe' then
    Categories := [TUnicodeCategory.ucClosePunctuation]
  else if Name = 'Pi' then
    Categories := [TUnicodeCategory.ucInitialPunctuation]
  else if Name = 'Pf' then
    Categories := [TUnicodeCategory.ucFinalPunctuation]
  else if Name = 'Po' then
    Categories := [TUnicodeCategory.ucOtherPunctuation]
  else if Name = 'S' then
    Categories := [TUnicodeCategory.ucMathSymbol, TUnicodeCategory.ucCurrencySymbol, TUnicodeCategory.ucModifierSymbol,
      TUnicodeCategory.ucOtherSymbol]
  else if Name = 'Sm' then
    Categories := [TUnicodeCategory.ucMathSymbol]
  else if Name = 'Sc' then
    Categories := [TUnicodeCategory.ucCurrencySymbol]
  else if Name = 'Sk' then
    Categories := [TUnicodeCategory.ucModifierSymbol]
  else if Name = 'So' then
    Categories := [TUnicodeCategory.ucOtherSymbol]
  else if Name = 'Z' then
    Categories := [TUnicodeCategory.ucSpaceSeparator, TUnicodeCategory.ucLineSeparator,
      TUnicodeCategory.ucParagraphSeparator]
  else if Name = 'Zs' then
    Categories := [TUnicodeCategory.ucSpaceSeparator]
  else if Name = 'Zl' then
    Categories := [TUnicodeCategory.ucLineSeparator]
  else if Name = 'Zp' then
    Categories := [TUnicodeCategory.ucParagraphSeparator]
  else if Name = 'C' then
    Categories := [TUnicodeCategory.ucControl, TUnicodeCategory.ucFormat, TUnicodeCategory.ucSurrogate,
      TUnicodeCategory.ucPrivateUse, TUnicodeCategory.ucUnassigned]
  else if Name = 'Cc' then
    Categories := [TUnicodeCategory.ucControl]
  else if Name = 'Cf' then
    Categories := [TUnicodeCategory.ucFormat]
  else if Name = 'Cs' then
    Categories := [TUnicodeCategory.ucSurrogate]
  else if Name = 'Co' then
    Categories := [TUnicodeCategory.ucPrivateUse]
  else if Name = 'Cn' then
    Categories := [TUnicodeCategory.ucUnassigned]
  else if Name = 'Any' then
    Categories := [Low(TUnicodeCategory)..High(TUnicodeCategory)]
  else
    Result := False;
end;

{ TNode }

procedure TNode.Add(Child: TNode);
begin
  SetLength(Children, System.Length(Children) + 1);
  Children[High(Children)] := Child;
end;

{ The shortest and longest text a node matches, in characters; -1 for no longest. }
procedure Lengths(Node: TNode; out MinLen, MaxLen: Integer);
var
  I, ChildMin, ChildMax: Integer;
begin
  case Node.Kind of
    nkChar, nkAny, nkClass:
      begin
        MinLen := 1;
        MaxLen := 1;
      end;
    nkConcat:
      begin
        MinLen := 0;
        MaxLen := 0;
        for I := 0 to High(Node.Children) do
        begin
          Lengths(Node.Children[I], ChildMin, ChildMax);
          Inc(MinLen, ChildMin);
          if (MaxLen < 0) or (ChildMax < 0) then
            MaxLen := -1
          else
            Inc(MaxLen, ChildMax);
        end;
      end;
    nkAlternation:
      begin
        Lengths(Node.Children[0], MinLen, MaxLen);
        for I := 1 to High(Node.Children) do
        begin
          Lengths(Node.Children[I], ChildMin, ChildMax);
          if ChildMin < MinLen then
            MinLen := ChildMin;
          if (MaxLen < 0) or (ChildMax < 0) then
            MaxLen := -1
          else if ChildMax > MaxLen then
            MaxLen := ChildMax;
        end;
      end;
    nkGroup, nkAtomic:
      Lengths(Node.Children[0], MinLen, MaxLen);
    nkRepeat:
      begin
        Lengths(Node.Children[0], ChildMin, ChildMax);
        MinLen := ChildMin * Node.Min;
        if ChildMax = 0 then
          MaxLen := 0
        else if (Node.Max < 0) or (ChildMax < 0) then
          MaxLen := -1
        else
          MaxLen := ChildMax * Node.Max;
      end;
    nkBackref:
      begin
        MinLen := 0;
        MaxLen := -1;
      end;
  else
    begin
      MinLen := 0;
      MaxLen := 0;
    end;
  end;
end;

{ TParser }

constructor TParser.Create(const Pattern: string);
begin
  inherited Create;
  FPattern := Pattern;
  FIndex := 1;
end;

destructor TParser.Destroy;
var
  I: Integer;
begin
  for I := 0 to FNodeCount - 1 do
    FNodes[I].Free;
  inherited Destroy;
end;

{ ERegularExpressionError at the offset (from 0) where the parser is. }
procedure TParser.Error(const Text: string);
begin
  raise ERegularExpressionError.Create(Format(SRegExExpressionError, [FIndex - 1, Text]));
end;

function TParser.NewNode(Kind: TNodeKind): TNode;
begin
  Result := TNode.Create;
  Result.Kind := Kind;
  Result.Group := -1;
  Result.Offset := FIndex - 1;
  if FNodeCount = System.Length(FNodes) then
    SetLength(FNodes, FNodeCount * 2 + 16);
  FNodes[FNodeCount] := Result;
  Inc(FNodeCount);
end;

function TParser.AtEnd: Boolean;
begin
  Result := FIndex > System.Length(FPattern);
end;

function TParser.Peek: Char;
begin
  if AtEnd then
    Result := #0
  else
    Result := FPattern[FIndex];
end;

{ White space and comments from # to the line's end, where the pattern's space is ignored. }
procedure TParser.SkipExtended(const Flags: TFlags);
begin
  if not (fExtended in Flags) then
    Exit;
  while not AtEnd do
    case FPattern[FIndex] of
      ' ', #9, #10, #11, #12, #13:
        Inc(FIndex);
      '#':
        while not AtEnd and (FPattern[FIndex] <> #10) do
          Inc(FIndex);
    else
      Break;
    end;
end;

function TParser.AddClass(const Cls: TCharClass): Integer;
begin
  Result := System.Length(Classes);
  SetLength(Classes, Result + 1);
  Classes[Result] := Cls;
end;

{ The whole pattern; its names and back-references checked. }
function TParser.Parse(Flags: TFlags): TNode;
var
  I, J: Integer;
  Found: Boolean;
begin
  Result := ParseAlternation(Flags);
  if not AtEnd then
    Error('unmatched parentheses');
  for I := 0 to High(FBackrefs) do
  begin
    if FBackrefs[I].GroupName <> '' then
    begin
      Found := False;
      for J := 0 to High(FNames) do
        if FNames[J] = FBackrefs[I].GroupName then
        begin
          FBackrefs[I].Group := FNameGroups[J];
          Found := True;
        end;
      if not Found then
      begin
        FIndex := FBackrefs[I].Offset + 1;
        Error('reference to non-existent subpattern');
      end;
    end;
    if (FBackrefs[I].Group < 1) or (FBackrefs[I].Group > FGroupCount) then
    begin
      FIndex := FBackrefs[I].Offset + 1;
      Error('reference to non-existent subpattern');
    end;
  end;
end;

function TParser.ParseAlternation(var Flags: TFlags): TNode;
var
  First: TNode;
begin
  First := ParseConcat(Flags);
  if Peek <> '|' then
    Exit(First);
  Result := NewNode(nkAlternation);
  Result.Add(First);
  while Peek = '|' do
  begin
    Inc(FIndex);
    Result.Add(ParseConcat(Flags));
  end;
end;

{ The atoms up to | or ), each with its quantifiers; \Q...\E's characters added one by one, a quantifier after them
  applying to the last. }
function TParser.ParseConcat(var Flags: TFlags): TNode;
var
  Atom: TNode;
  I: Integer;
begin
  Result := NewNode(nkConcat);
  while True do
  begin
    SkipExtended(Flags);
    if AtEnd or (Peek = '|') or (Peek = ')') then
      Break;
    Atom := ParseAtom(Flags);
    if Atom = nil then
      Continue;
    if Atom.Kind = nkConcat then
    begin
      for I := 0 to High(Atom.Children) - 1 do
        Result.Add(Atom.Children[I]);
      if System.Length(Atom.Children) > 0 then
        Result.Add(ParseQuantifier(Atom.Children[High(Atom.Children)], Flags));
    end
    else
      Result.Add(ParseQuantifier(Atom, Flags));
  end;
  if System.Length(Result.Children) = 1 then
    Result := Result.Children[0];
end;

{ The quantifiers after an atom: *, +, ?, and n, n, or n,m in braces, each lazy after ? and possessive after +; a brace
  that does not begin one is a character. }
function TParser.ParseQuantifier(Atom: TNode; const Flags: TFlags): TNode;
var
  Min, Max, Save: Integer;
  Quantified: Boolean;

  function ReadNumber(out Value: Integer): Boolean;
  begin
    Result := False;
    Value := 0;
    while not AtEnd and CharInSet(FPattern[FIndex], ['0'..'9']) do
    begin
      if Value <= MaxRepeat then
        Value := Value * 10 + Ord(FPattern[FIndex]) - Ord('0');
      Inc(FIndex);
      Result := True;
    end;
  end;

begin
  Result := Atom;
  Quantified := False;
  while True do
  begin
    SkipExtended(Flags);
    if AtEnd then
      Break;
    case FPattern[FIndex] of
      '*':
        begin
          Min := 0;
          Max := -1;
          Inc(FIndex);
        end;
      '+':
        begin
          Min := 1;
          Max := -1;
          Inc(FIndex);
        end;
      '?':
        begin
          Min := 0;
          Max := 1;
          Inc(FIndex);
        end;
      '{':
        begin
          Save := FIndex;
          Inc(FIndex);
          if not ReadNumber(Min) then
          begin
            FIndex := Save;
            Break;
          end;
          Max := Min;
          if Peek = ',' then
          begin
            Inc(FIndex);
            if not ReadNumber(Max) then
              Max := -1;
          end;
          if Peek <> '}' then
          begin
            FIndex := Save;
            Break;
          end;
          Inc(FIndex);
          if (Min > MaxRepeat) or (Max > MaxRepeat) then
            Error('number too big in {} quantifier');
          if (Max >= 0) and (Max < Min) then
            Error('numbers out of order in {} quantifier');
        end;
    else
      Break;
    end;
    if Quantified then
      Error('nothing to repeat');
    Quantified := True;
    Result := NewNode(nkRepeat);
    Result.Add(Atom);
    Result.Min := Min;
    Result.Max := Max;
    Result.Lazy := fUngreedy in Flags;
    if Peek = '?' then
    begin
      Result.Lazy := not Result.Lazy;
      Inc(FIndex);
    end
    else if Peek = '+' then
    begin
      Result.Possessive := True;
      Result.Lazy := False;
      Inc(FIndex);
    end;
  end;
end;

function TParser.CharNode(Code: Integer; const Flags: TFlags): TNode;
begin
  Result := NewNode(nkChar);
  Result.Code := Code;
  Result.IgnoreCase := fIgnoreCase in Flags;
end;

{ A character's code at the parser, a surrogate pair's as one. }
function TParser.ReadCode: Integer;
begin
  Result := Ord(FPattern[FIndex]);
  if (Result >= $D800) and (Result <= $DBFF) and (FIndex < System.Length(FPattern))
    and (Ord(FPattern[FIndex + 1]) >= $DC00) and (Ord(FPattern[FIndex + 1]) <= $DFFF) then
  begin
    Result := $10000 + (Result - $D800) shl 10 + (Ord(FPattern[FIndex + 1]) - $DC00);
    Inc(FIndex);
  end;
  Inc(FIndex);
end;

function TParser.ParseAtom(var Flags: TFlags): TNode;
var
  Cls: TCharClass;
begin
  case FPattern[FIndex] of
    '(':
      Result := ParseGroup(Flags);
    '[':
      Result := ParseClass(Flags);
    '.':
      begin
        Inc(FIndex);
        Result := NewNode(nkAny);
        Result.DotAll := fDotAll in Flags;
      end;
    '^':
      begin
        Inc(FIndex);
        Result := NewNode(nkAssert);
        if fMultiLine in Flags then
          Result.Assert := akMultiLineStart
        else
          Result.Assert := akLineStart;
      end;
    '$':
      begin
        Inc(FIndex);
        Result := NewNode(nkAssert);
        if fMultiLine in Flags then
          Result.Assert := akMultiLineEnd
        else
          Result.Assert := akLineEnd;
      end;
    '\':
      Result := ParseEscape(Flags);
    '*', '+', '?':
      begin
        Error('nothing to repeat');
        Result := nil;
      end;
  else
    if (FPattern[FIndex] = '{') and (FIndex < System.Length(FPattern)) and CharInSet(FPattern[FIndex + 1], ['0'..'9']) then
    begin
      Result := ParseQuantifier(NewNode(nkEmpty), Flags);
      if Result.Kind = nkRepeat then
      begin
        FIndex := Result.Offset + 1;
        Error('nothing to repeat');
      end;
    end;
    Result := CharNode(ReadCode, Flags);
  end;
  if (Result <> nil) and (Result.Kind = nkClass) then
  begin
    Cls := Classes[Result.ClassIndex];
    Cls.IgnoreCase := fIgnoreCase in Flags;
    Classes[Result.ClassIndex] := Cls;
  end;
end;

{ A name up to its terminator, of letters, digits and underscores, not beginning with a digit. }
function TParser.ReadName(Terminator: Char): string;
var
  Start: Integer;
begin
  Start := FIndex;
  while not AtEnd and (CharInSet(FPattern[FIndex], ['A'..'Z', 'a'..'z', '0'..'9', '_'])) do
    Inc(FIndex);
  Result := Copy(FPattern, Start, FIndex - Start);
  if (Result = '') or CharInSet(Result[1], ['0'..'9']) or (Peek <> Terminator) then
    Error('syntax error in subpattern name (missing terminator)');
  Inc(FIndex);
end;

function TParser.ParseGroup(var Flags: TFlags): TNode;
var
  Inner: TFlags;
  Name: string;
  Group, I: Integer;
  Setting: Boolean;
  Node: TNode;
begin
  Inc(FIndex);
  Inner := Flags;
  Group := -1;
  Name := '';
  Node := nil;
  if Peek = '*' then
    Error('this construct is not supported');
  if Peek = '?' then
  begin
    Inc(FIndex);
    case Peek of
      ':':
        Inc(FIndex);
      '>':
        begin
          Inc(FIndex);
          Node := NewNode(nkAtomic);
        end;
      '=', '!':
        begin
          Node := NewNode(nkLook);
          Node.Negative := Peek = '!';
          Inc(FIndex);
        end;
      '#':
        begin
          while not AtEnd and (Peek <> ')') do
            Inc(FIndex);
          if AtEnd then
            Error('missing ) after comment');
          Inc(FIndex);
          Exit(nil);
        end;
      '<':
        begin
          Inc(FIndex);
          if (Peek = '=') or (Peek = '!') then
          begin
            Node := NewNode(nkLook);
            Node.Behind := True;
            Node.Negative := Peek = '!';
            Inc(FIndex);
          end
          else
            Name := ReadName('>');
        end;
      'P':
        begin
          Inc(FIndex);
          if Peek = '<' then
          begin
            Inc(FIndex);
            Name := ReadName('>');
          end
          else if Peek = '=' then
          begin
            Inc(FIndex);
            Node := NewNode(nkBackref);
            Node.GroupName := ReadName(')');
            Node.IgnoreCase := fIgnoreCase in Flags;
            SetLength(FBackrefs, System.Length(FBackrefs) + 1);
            FBackrefs[High(FBackrefs)] := Node;
            Exit(Node);
          end
          else
            Error('this construct is not supported');
        end;
      '''':
        begin
          Inc(FIndex);
          Name := ReadName('''');
        end;
    else
      begin
        Setting := True;
        while not AtEnd and (Peek <> ')') and (Peek <> ':') do
        begin
          case Peek of
            '-':
              Setting := False;
            'i':
              if Setting then Include(Inner, fIgnoreCase) else Exclude(Inner, fIgnoreCase);
            'm':
              if Setting then Include(Inner, fMultiLine) else Exclude(Inner, fMultiLine);
            's':
              if Setting then Include(Inner, fDotAll) else Exclude(Inner, fDotAll);
            'x':
              if Setting then Include(Inner, fExtended) else Exclude(Inner, fExtended);
            'n':
              if Setting then Include(Inner, fExplicit) else Exclude(Inner, fExplicit);
            'U':
              if Setting then Include(Inner, fUngreedy) else Exclude(Inner, fUngreedy);
            'J':
              ;
          else
            Error('unrecognized character after (? or (?-');
          end;
          Inc(FIndex);
        end;
        if AtEnd then
          Error('missing )');
        if Peek = ')' then
        begin
          Inc(FIndex);
          Flags := Inner;
          Exit(nil);
        end;
        Inc(FIndex);
      end;
    end;
  end
  else if not (fExplicit in Flags) then
  begin
    Inc(FGroupCount);
    Group := FGroupCount;
  end;
  if Name <> '' then
  begin
    for I := 0 to High(FNames) do
      if FNames[I] = Name then
        Error('two named subpatterns have the same name');
    Inc(FGroupCount);
    Group := FGroupCount;
    SetLength(FNames, System.Length(FNames) + 1);
    FNames[High(FNames)] := Name;
    SetLength(FNameGroups, System.Length(FNameGroups) + 1);
    FNameGroups[High(FNameGroups)] := Group;
  end;
  if Node = nil then
  begin
    Node := NewNode(nkGroup);
    Node.Group := Group;
  end;
  Node.Add(ParseAlternation(Inner));
  if Peek <> ')' then
    Error('missing )');
  Inc(FIndex);
  Result := Node;
end;

{ A Unicode property after \p or \P: a letter, or a name in braces, ^ first negating it. }
function TParser.ReadProperty(Negated: Boolean): TClassItem;
var
  Name: string;
  Start: Integer;
begin
  if AtEnd then
    Error('malformed \P or \p sequence');
  if Peek = '{' then
  begin
    Inc(FIndex);
    if Peek = '^' then
    begin
      Negated := not Negated;
      Inc(FIndex);
    end;
    Start := FIndex;
    while not AtEnd and (Peek <> '}') do
      Inc(FIndex);
    if AtEnd then
      Error('malformed \P or \p sequence');
    Name := Copy(FPattern, Start, FIndex - Start);
    Inc(FIndex);
  end
  else
  begin
    Name := FPattern[FIndex];
    Inc(FIndex);
  end;
  Result.Categorized := True;
  Result.Negated := Negated;
  Result.Ranges := nil;
  if not CategoriesOf(Name, Result.Categories) then
    Error('unknown property name after \P or \p');
end;

{ A class escape's item (\d, \w, \s, \h, \v, their negations, \p and \P), with the parser after it; False for another
  escape. }
function TParser.ReadClassEscape(C: Char; out Item: TClassItem): Boolean;
begin
  Result := EscapeItem(C, Item);
  if Result then
    Inc(FIndex)
  else if (C = 'p') or (C = 'P') then
  begin
    Inc(FIndex);
    Item := ReadProperty(C = 'P');
    Result := True;
  end;
end;

{ A character escape's code, with the parser after it: \t, \n, \r, \f, \e, \a, \0 and octal digits, \xhh and \x with
  hexadecimal digits in braces, \cX, and any other character as itself. }
function TParser.ReadCharEscape(InClass: Boolean): Integer;
var
  C: Char;
  Digits: Integer;

  function HexValue(Ch: Char): Integer;
  begin
    case Ch of
      '0'..'9': Result := Ord(Ch) - Ord('0');
      'a'..'f': Result := Ord(Ch) - Ord('a') + 10;
      'A'..'F': Result := Ord(Ch) - Ord('A') + 10;
    else
      Result := -1;
    end;
  end;

begin
  C := FPattern[FIndex];
  Inc(FIndex);
  case C of
    't': Result := 9;
    'n': Result := 10;
    'r': Result := 13;
    'f': Result := 12;
    'e': Result := 27;
    'a': Result := 7;
    'b':
      if InClass then
        Result := 8
      else
        Result := Ord('b');
    '0'..'7':
      begin
        Result := Ord(C) - Ord('0');
        Digits := 1;
        while (Digits < 3) and not AtEnd and CharInSet(Peek, ['0'..'7']) do
        begin
          Result := Result * 8 + Ord(Peek) - Ord('0');
          Inc(FIndex);
          Inc(Digits);
        end;
      end;
    'x':
      begin
        Result := 0;
        if Peek = '{' then
        begin
          Inc(FIndex);
          while not AtEnd and (HexValue(Peek) >= 0) do
          begin
            Result := Result * 16 + HexValue(Peek);
            if Result > $10FFFF then
              Error('character value in \x{} or \o{} is too large');
            Inc(FIndex);
          end;
          if Peek <> '}' then
            Error('missing terminating } in \x{}');
          Inc(FIndex);
        end
        else
        begin
          Digits := 0;
          while (Digits < 2) and not AtEnd and (HexValue(Peek) >= 0) do
          begin
            Result := Result * 16 + HexValue(Peek);
            Inc(FIndex);
            Inc(Digits);
          end;
        end;
      end;
    'c':
      begin
        if AtEnd then
          Error('\c at end of pattern');
        Result := Ord(UpCase(Peek)) xor $40;
        Inc(FIndex);
      end;
  else
    begin
      Dec(FIndex);
      Result := ReadCode;
    end;
  end;
end;

{ An escape outside a class: an assertion, a back-reference, a class, \Q...\E, \R, or a character. }
function TParser.ParseEscape(const Flags: TFlags): TNode;
var
  C: Char;
  Item: TClassItem;
  Cls: TCharClass;
  Number, Start, Save: Integer;
  Negative: Boolean;
  Terminator: Char;
  Alt: TNode;
begin
  Inc(FIndex);
  if AtEnd then
    Error('\ at end of pattern');
  C := FPattern[FIndex];
  case C of
    'b', 'B', 'A', 'Z', 'z', 'G':
      begin
        Inc(FIndex);
        Result := NewNode(nkAssert);
        case C of
          'b': Result.Assert := akWordBoundary;
          'B': Result.Assert := akNotWordBoundary;
          'A': Result.Assert := akTextStart;
          'Z': Result.Assert := akTextEndNewLine;
          'z': Result.Assert := akTextEnd;
        else
          Result.Assert := akSearchStart;
        end;
        Exit;
      end;
    '1'..'9':
      begin
        Save := FIndex;
        Number := 0;
        while not AtEnd and CharInSet(Peek, ['0'..'9']) and (Number < 1000) do
        begin
          Number := Number * 10 + Ord(Peek) - Ord('0');
          Inc(FIndex);
        end;
        if (Number < 10) or (Number <= FGroupCount) then
        begin
          Result := NewNode(nkBackref);
          Result.Offset := Save - 2;
          Result.Group := Number;
          Result.IgnoreCase := fIgnoreCase in Flags;
          SetLength(FBackrefs, System.Length(FBackrefs) + 1);
          FBackrefs[High(FBackrefs)] := Result;
          Exit;
        end;
        FIndex := Save;
        if CharInSet(C, ['8', '9']) then
        begin
          Inc(FIndex);
          Exit(CharNode(Ord(C), Flags));
        end;
        Exit(CharNode(ReadCharEscape(False), Flags));
      end;
    'g', 'k':
      begin
        Result := NewNode(nkBackref);
        Result.IgnoreCase := fIgnoreCase in Flags;
        Inc(FIndex);
        Terminator := #0;
        case Peek of
          '{': Terminator := '}';
          '<': Terminator := '>';
          '''': Terminator := '''';
        end;
        if Terminator <> #0 then
          Inc(FIndex);
        Negative := (C = 'g') and (Peek = '-');
        if Negative then
          Inc(FIndex);
        if (C = 'g') and CharInSet(Peek, ['0'..'9']) then
        begin
          Number := 0;
          Start := FIndex;
          while not AtEnd and CharInSet(Peek, ['0'..'9']) and (Number < 1000) do
          begin
            Number := Number * 10 + Ord(Peek) - Ord('0');
            Inc(FIndex);
          end;
          if Negative then
            Number := FGroupCount + 1 - Number;
          Result.Group := Number;
          if Terminator <> #0 then
          begin
            if Peek <> Terminator then
              Error('a numbered reference must not be zero');
            Inc(FIndex);
          end;
          if Number < 1 then
          begin
            FIndex := Start;
            Error('reference to non-existent subpattern');
          end;
        end
        else if (Terminator <> #0) and not Negative then
          Result.GroupName := ReadName(Terminator)
        else
          Error('\g is not followed by a braced, angle-bracketed, or quoted name/number or by a plain number');
        SetLength(FBackrefs, System.Length(FBackrefs) + 1);
        FBackrefs[High(FBackrefs)] := Result;
        Exit;
      end;
    'Q':
      begin
        Inc(FIndex);
        Result := NewNode(nkConcat);
        while not AtEnd and not ((Peek = '\') and (FIndex < System.Length(FPattern)) and (FPattern[FIndex + 1] = 'E')) do
          Result.Add(CharNode(ReadCode, Flags));
        if not AtEnd then
          Inc(FIndex, 2);
        Exit;
      end;
    'E':
      begin
        Inc(FIndex);
        Exit(NewNode(nkEmpty));
      end;
    'R':
      begin
        Inc(FIndex);
        Result := NewNode(nkAtomic);
        Alt := NewNode(nkAlternation);
        Result.Add(Alt);
        Alt.Add(NewNode(nkConcat));
        Alt.Children[0].Add(CharNode(13, []));
        Alt.Children[0].Add(CharNode(10, []));
        Cls.Negated := False;
        Cls.IgnoreCase := False;
        SetLength(Cls.Items, 1);
        Cls.Items[0] := RangeItem([Range(10, 13), Range($85, $85), Range($2028, $2029)], False);
        Alt.Add(NewNode(nkClass));
        Alt.Children[1].ClassIndex := AddClass(Cls);
        Exit;
      end;
    'N':
      begin
        Inc(FIndex);
        Result := NewNode(nkAny);
        Result.DotAll := False;
        Exit;
      end;
    'K', 'X', 'C':
      Error('this construct is not supported');
  end;
  if ReadClassEscape(C, Item) then
  begin
    Cls.Negated := False;
    Cls.IgnoreCase := False;
    SetLength(Cls.Items, 1);
    Cls.Items[0] := Item;
    Result := NewNode(nkClass);
    Result.ClassIndex := AddClass(Cls);
    Exit;
  end;
  Result := CharNode(ReadCharEscape(False), Flags);
end;

{ A class in brackets: ^ negating it, ] first a character, ranges, escapes and POSIX's classes. }
function TParser.ParseClass(const Flags: TFlags): TNode;
var
  Cls: TCharClass;
  Item: TClassItem;
  LowCode, HighCode, Close: Integer;
  First, IsChar, PosixNegated: Boolean;
  Name: string;

  procedure AddItem(const AItem: TClassItem);
  begin
    SetLength(Cls.Items, System.Length(Cls.Items) + 1);
    Cls.Items[System.High(Cls.Items)] := AItem;
  end;

  { The next member: a character (IsChar, its code in Code) or an item. }
  procedure ReadMember(out Code: Integer; out IsCharacter: Boolean; out AItem: TClassItem);
  var
    C: Char;
  begin
    IsCharacter := True;
    Code := 0;
    if FPattern[FIndex] = '\' then
    begin
      Inc(FIndex);
      if AtEnd then
        Error('\ at end of pattern');
      C := FPattern[FIndex];
      if ReadClassEscape(C, AItem) then
        IsCharacter := False
      else
        Code := ReadCharEscape(True);
    end
    else
      Code := ReadCode;
  end;

begin
  Inc(FIndex);
  Cls.Negated := False;
  Cls.IgnoreCase := fIgnoreCase in Flags;
  Cls.Items := nil;
  if Peek = '^' then
  begin
    Cls.Negated := True;
    Inc(FIndex);
  end;
  First := True;
  while True do
  begin
    if AtEnd then
      Error('missing terminating ] for character class');
    if (FPattern[FIndex] = ']') and not First then
    begin
      Inc(FIndex);
      Break;
    end;
    First := False;
    if (FPattern[FIndex] = '[') and (FIndex < System.Length(FPattern)) and (FPattern[FIndex + 1] = ':') then
    begin
      Close := Pos(':]', FPattern, FIndex + 2);
      if Close > 0 then
      begin
        Name := Copy(FPattern, FIndex + 2, Close - FIndex - 2);
        PosixNegated := (Name <> '') and (Name[1] = '^');
        if PosixNegated then
          Delete(Name, 1, 1);
        if not PosixItem(Name, PosixNegated, Item) then
          Error('unknown POSIX class name');
        AddItem(Item);
        FIndex := Close + 2;
        Continue;
      end;
    end;
    ReadMember(LowCode, IsChar, Item);
    if not IsChar then
    begin
      AddItem(Item);
      Continue;
    end;
    if (Peek = '-') and (FIndex < System.Length(FPattern)) and (FPattern[FIndex + 1] <> ']') then
    begin
      Inc(FIndex);
      ReadMember(HighCode, IsChar, Item);
      if not IsChar then
      begin
        AddItem(RangeItem([Range(LowCode, LowCode), Range(Ord('-'), Ord('-'))], False));
        AddItem(Item);
        Continue;
      end;
      if HighCode < LowCode then
        Error('range out of order in character class');
      AddItem(RangeItem([Range(LowCode, HighCode)], False));
    end
    else
      AddItem(RangeItem([Range(LowCode, LowCode)], False));
  end;
  Result := NewNode(nkClass);
  Result.ClassIndex := AddClass(Cls);
end;

{ TRegExEngine }

{ The pattern parsed and compiled: the options as PCRE's flags, the program ending in opMatch. }
constructor TRegExEngine.Create(const Pattern: string; Options: TRegExOptions);
var
  Parser: TParser;
  Root, First: TNode;
  Flags: TFlags;
begin
  inherited Create;
  if Pattern = '' then
    raise ERegularExpressionError.Create(SRegExMissingExpression);
  Flags := [];
  if roIgnoreCase in Options then
    Include(Flags, fIgnoreCase);
  if roMultiLine in Options then
    Include(Flags, fMultiLine);
  if roSingleLine in Options then
    Include(Flags, fDotAll);
  if roIgnorePatternSpace in Options then
    Include(Flags, fExtended);
  if roExplicitCapture in Options then
    Include(Flags, fExplicit);
  FNotEmpty := roNotEmpty in Options;
  Parser := TParser.Create(Pattern);
  try
    Root := Parser.Parse(Flags);
    FClasses := Parser.Classes;
    FGroupCount := Parser.GroupCount;
    FNames := Parser.Names;
    FNameGroups := Parser.NameGroups;
    First := Root;
    while (First.Kind = nkConcat) and (System.Length(First.Children) > 0) do
      First := First.Children[0];
    FAnchored := (First.Kind = nkAssert) and (First.Assert in [akLineStart, akTextStart, akSearchStart]);
    Compile(Root);
    Emit(opMatch);
  finally
    Parser.Free;
  end;
end;

function TRegExEngine.GroupCount: Integer;
begin
  Result := FGroupCount;
end;

function TRegExEngine.GroupNumber(const Name: string): Integer;
var
  I: Integer;
begin
  for I := 0 to High(FNames) do
    if FNames[I] = Name then
      Exit(FNameGroups[I]);
  Result := -1;
end;

function TRegExEngine.Emit(Op: TOp; A, B: Integer): Integer;
begin
  if FCount >= MaxProgram then
    raise ERegularExpressionError.Create(Format(SRegExExpressionError, [0, 'regular expression is too large']));
  if FCount = System.Length(FProgram) then
    SetLength(FProgram, FCount * 2 + 16);
  FProgram[FCount].Op := Op;
  FProgram[FCount].A := A;
  FProgram[FCount].B := B;
  FProgram[FCount].C := 0;
  FProgram[FCount].D := 0;
  FProgram[FCount].E := 0;
  Result := FCount;
  Inc(FCount);
end;

procedure TRegExEngine.Compile(Node: TNode);
var
  I, Split, Jump, MinLen, MaxLen, Look: Integer;
  Jumps: TArray<Integer>;
begin
  case Node.Kind of
    nkEmpty:
      ;
    nkChar:
      if Node.IgnoreCase and ((LowerCode(Node.Code) <> Node.Code) or (UpperCode(Node.Code) <> Node.Code)) then
        Emit(opCharFold, LowerCode(Node.Code), UpperCode(Node.Code))
      else
        Emit(opChar, Node.Code);
    nkAny:
      if Node.DotAll then
        Emit(opAny)
      else
        Emit(opAnyNoNewLine);
    nkClass:
      Emit(opClass, Node.ClassIndex);
    nkAssert:
      Emit(opAssert, Ord(Node.Assert));
    nkConcat:
      for I := 0 to High(Node.Children) do
        Compile(Node.Children[I]);
    nkAlternation:
      begin
        SetLength(Jumps, System.Length(Node.Children) - 1);
        for I := 0 to High(Node.Children) do
          if I < High(Node.Children) then
          begin
            Split := Emit(opSplit, FCount + 1);
            Compile(Node.Children[I]);
            Jumps[I] := Emit(opJump);
            FProgram[Split].B := FCount;
          end
          else
            Compile(Node.Children[I]);
        for Jump in Jumps do
          FProgram[Jump].A := FCount;
      end;
    nkGroup:
      if Node.Group >= 0 then
      begin
        Emit(opSave, 2 * Node.Group);
        Compile(Node.Children[0]);
        Emit(opSave, 2 * Node.Group + 1);
      end
      else
        Compile(Node.Children[0]);
    nkRepeat:
      if Node.Possessive then
      begin
        Look := Emit(opAtomic);
        Node.Possessive := False;
        CompileRepeat(Node);
        Node.Possessive := True;
        Emit(opSucceed);
        FProgram[Look].A := FCount;
      end
      else
        CompileRepeat(Node);
    nkBackref:
      Emit(opBackref, Node.Group, Ord(Node.IgnoreCase));
    nkAtomic:
      begin
        Look := Emit(opAtomic);
        Compile(Node.Children[0]);
        Emit(opSucceed);
        FProgram[Look].A := FCount;
      end;
    nkLook:
      begin
        Look := Emit(opLook);
        FProgram[Look].B := Ord(Node.Behind) or (Ord(Node.Negative) shl 1);
        if Node.Behind then
        begin
          Lengths(Node.Children[0], MinLen, MaxLen);
          if MaxLen < 0 then
            raise ERegularExpressionError.Create(Format(SRegExExpressionError, [Node.Offset, 'lookbehind assertion is not fixed length']));
          FProgram[Look].C := MinLen;
          FProgram[Look].D := MaxLen;
          FProgram[Look].E := FRegisterCount;
          Inc(FRegisterCount);
        end;
        Compile(Node.Children[0]);
        if Node.Behind then
          Emit(opPosition, FProgram[Look].E);
        Emit(opSucceed);
        FProgram[Look].A := FCount;
      end;
  end;
end;

{ A repetition: its least count of copies, then the optional ones, each a choice of one more or the rest (in the other
  order where it is lazy), or a loop where it has no most; an iteration that may match nothing ends the loop where it
  does, its captures kept, as PCRE's does. }
procedure TRegExEngine.CompileRepeat(Node: TNode);
var
  I, Loop, Split, MinLen, MaxLen, Register, Check: Integer;
  Exits: TArray<Integer>;
  Child: TNode;
begin
  Child := Node.Children[0];
  for I := 1 to Node.Min do
    Compile(Child);
  if Node.Max < 0 then
  begin
    Lengths(Child, MinLen, MaxLen);
    Loop := Emit(opSplit);
    Register := -1;
    if MinLen = 0 then
    begin
      Register := FRegisterCount;
      Inc(FRegisterCount);
      Emit(opMark, Register);
    end;
    Compile(Child);
    Check := -1;
    if Register >= 0 then
      Check := Emit(opCheck, Register);
    Emit(opJump, Loop);
    if Check >= 0 then
      FProgram[Check].B := FCount;
    if Node.Lazy then
    begin
      FProgram[Loop].A := FCount;
      FProgram[Loop].B := Loop + 1;
    end
    else
    begin
      FProgram[Loop].A := Loop + 1;
      FProgram[Loop].B := FCount;
    end;
  end
  else
  begin
    SetLength(Exits, Node.Max - Node.Min);
    for I := 0 to Node.Max - Node.Min - 1 do
    begin
      Split := Emit(opSplit);
      Exits[I] := Split;
      Compile(Child);
    end;
    for Split in Exits do
      if Node.Lazy then
      begin
        FProgram[Split].B := Split + 1;
        FProgram[Split].A := FCount;
      end
      else
      begin
        FProgram[Split].A := Split + 1;
        FProgram[Split].B := FCount;
      end;
  end;
end;

procedure TRegExEngine.Push(Kind: TFrameKind; A, B: Integer);
begin
  if FTop = System.Length(FStack) then
    SetLength(FStack, FTop * 2 + 64);
  FStack[FTop].Kind := Kind;
  FStack[FTop].A := A;
  FStack[FTop].B := B;
  Inc(FTop);
end;

{ Back to the last choice above Base, undoing what changed after it; False where there is none. }
function TRegExEngine.Backtrack(Base: Integer; var PC, Pos: Integer): Boolean;
begin
  while FTop > Base do
  begin
    Dec(FTop);
    case FStack[FTop].Kind of
      fkBranch:
        begin
          PC := FStack[FTop].A;
          Pos := FStack[FTop].B;
          Inc(FBacktracks);
          if FBacktracks > MaxBacktracks then
            raise ERegularExpressionError.Create(SRegExMatchLimit);
          Exit(True);
        end;
      fkSlot:
        FSlots[FStack[FTop].A] := FStack[FTop].B;
      fkRegister:
        FRegisters[FStack[FTop].A] := FStack[FTop].B;
    end;
  end;
  Result := False;
end;

{ Everything above Mark undone and dropped. }
procedure TRegExEngine.Unwind(Mark: Integer);
begin
  while FTop > Mark do
  begin
    Dec(FTop);
    case FStack[FTop].Kind of
      fkSlot:
        FSlots[FStack[FTop].A] := FStack[FTop].B;
      fkRegister:
        FRegisters[FStack[FTop].A] := FStack[FTop].B;
    end;
  end;
end;

{ The choices above Mark dropped, what changed kept to be undone. }
procedure TRegExEngine.CutBranches(Mark: Integer);
var
  I, J: Integer;
begin
  J := Mark;
  for I := Mark to FTop - 1 do
    if FStack[I].Kind <> fkBranch then
    begin
      FStack[J] := FStack[I];
      Inc(J);
    end;
  FTop := J;
end;

function TRegExEngine.CodeAt(Pos: Integer; out Len: Integer): Integer;
var
  Next: Integer;
begin
  Result := Ord(FInput[Pos]);
  Len := 1;
  if (Result >= $D800) and (Result <= $DBFF) and (Pos + 1 < FEnd) then
  begin
    Next := Ord(FInput[Pos + 1]);
    if (Next >= $DC00) and (Next <= $DFFF) then
    begin
      Result := $10000 + (Result - $D800) shl 10 + (Next - $DC00);
      Len := 2;
    end;
  end;
end;

function TRegExEngine.IsWordAt(Pos: Integer): Boolean;
begin
  Result := (Pos >= 1) and (Pos < FEnd) and IsWordCode(Ord(FInput[Pos]));
end;

{ The assertions, with CR, LF and CR LF each ending a line. }
function TRegExEngine.AssertHolds(Kind: TAssertKind; Pos: Integer): Boolean;
begin
  case Kind of
    akLineStart, akTextStart:
      Result := Pos = 1;
    akMultiLineStart:
      Result := (Pos = 1) or ((Pos < FEnd) and ((FInput[Pos - 1] = #10)
        or ((FInput[Pos - 1] = #13) and (FInput[Pos] <> #10))));
    akLineEnd, akTextEndNewLine:
      Result := (Pos = FEnd)
        or ((Pos = FEnd - 1) and ((FInput[Pos] = #13) or ((FInput[Pos] = #10) and not ((Pos > 1) and (FInput[Pos - 1] = #13)))))
        or ((Pos = FEnd - 2) and (FInput[Pos] = #13) and (FInput[Pos + 1] = #10));
    akMultiLineEnd:
      Result := (Pos = FEnd) or (FInput[Pos] = #13) or ((FInput[Pos] = #10) and not ((Pos > 1) and (FInput[Pos - 1] = #13)));
    akTextEnd:
      Result := Pos = FEnd;
    akWordBoundary:
      Result := IsWordAt(Pos - 1) <> IsWordAt(Pos);
    akNotWordBoundary:
      Result := IsWordAt(Pos - 1) = IsWordAt(Pos);
  else
    Result := Pos = FSearchStart;
  end;
end;

function ItemsMatch(const Cls: TCharClass; Code: Integer): Boolean;
var
  I, J: Integer;
  Hit: Boolean;
begin
  for I := 0 to High(Cls.Items) do
  begin
    if Cls.Items[I].Categorized then
      Hit := CategoryOf(Code) in Cls.Items[I].Categories
    else
    begin
      Hit := False;
      for J := 0 to High(Cls.Items[I].Ranges) do
        if (Code >= Cls.Items[I].Ranges[J].Low) and (Code <= Cls.Items[I].Ranges[J].High) then
        begin
          Hit := True;
          Break;
        end;
    end;
    if Hit <> Cls.Items[I].Negated then
      Exit(True);
  end;
  Result := False;
end;

function TRegExEngine.ClassMatches(const Cls: TCharClass; Code: Integer): Boolean;
begin
  Result := ItemsMatch(Cls, Code);
  if not Result and Cls.IgnoreCase then
    Result := ItemsMatch(Cls, LowerCode(Code)) or ItemsMatch(Cls, UpperCode(Code));
  Result := Result <> Cls.Negated;
end;

{ The program from PC at Pos, to its opMatch or to the opSucceed that ends a sub-program: True with the position it
  ends at, the choices it left above the stack's top as it was; False with everything it changed undone. }
function TRegExEngine.Run(PC, Pos: Integer; out EndPos: Integer): Boolean;
var
  Base, Len, Code, Mark, Start, Lowest, NewPos, GroupStart, GroupEnd, I: Integer;
  Instr: TInstr;
  Ok, Found, Behind, Negative: Boolean;
begin
  Base := FTop;
  while True do
  begin
    Instr := FProgram[PC];
    Ok := True;
    case Instr.Op of
      opChar:
        if (Pos < FEnd) and (CodeAt(Pos, Len) = Instr.A) then
        begin
          Inc(Pos, Len);
          Inc(PC);
        end
        else
          Ok := False;
      opCharFold:
        begin
          Ok := Pos < FEnd;
          if Ok then
          begin
            Code := CodeAt(Pos, Len);
            Ok := (Code = Instr.A) or (Code = Instr.B) or (LowerCode(Code) = Instr.A) or (UpperCode(Code) = Instr.B);
            if Ok then
            begin
              Inc(Pos, Len);
              Inc(PC);
            end;
          end;
        end;
      opAny:
        if Pos < FEnd then
        begin
          CodeAt(Pos, Len);
          Inc(Pos, Len);
          Inc(PC);
        end
        else
          Ok := False;
      opAnyNoNewLine:
        if (Pos < FEnd) and (FInput[Pos] <> #10) and (FInput[Pos] <> #13) then
        begin
          CodeAt(Pos, Len);
          Inc(Pos, Len);
          Inc(PC);
        end
        else
          Ok := False;
      opClass:
        begin
          Ok := (Pos < FEnd) and ClassMatches(FClasses[Instr.A], CodeAt(Pos, Len));
          if Ok then
          begin
            Inc(Pos, Len);
            Inc(PC);
          end;
        end;
      opAssert:
        if AssertHolds(TAssertKind(Instr.A), Pos) then
          Inc(PC)
        else
          Ok := False;
      opSave:
        begin
          Push(fkSlot, Instr.A, FSlots[Instr.A]);
          FSlots[Instr.A] := Pos;
          Inc(PC);
        end;
      opJump:
        PC := Instr.A;
      opSplit:
        begin
          Push(fkBranch, Instr.B, Pos);
          PC := Instr.A;
        end;
      opBackref:
        begin
          GroupStart := FSlots[2 * Instr.A];
          GroupEnd := FSlots[2 * Instr.A + 1];
          Ok := (GroupStart >= 0) and (GroupEnd >= GroupStart) and (Pos + GroupEnd - GroupStart <= FEnd);
          if Ok then
            for I := 0 to GroupEnd - GroupStart - 1 do
              if (FInput[GroupStart + I] <> FInput[Pos + I]) and ((Instr.B = 0)
                or (LowerCode(Ord(FInput[GroupStart + I])) <> LowerCode(Ord(FInput[Pos + I])))) then
              begin
                Ok := False;
                Break;
              end;
          if Ok then
          begin
            Inc(Pos, GroupEnd - GroupStart);
            Inc(PC);
          end;
        end;
      opMark:
        begin
          Push(fkRegister, Instr.A, FRegisters[Instr.A]);
          FRegisters[Instr.A] := Pos;
          Inc(PC);
        end;
      opCheck:
        if Pos <> FRegisters[Instr.A] then
          Inc(PC)
        else
          PC := Instr.B;
      opPosition:
        if Pos = FRegisters[Instr.A] then
          Inc(PC)
        else
          Ok := False;
      opAtomic:
        begin
          Mark := FTop;
          if Run(PC + 1, Pos, NewPos) then
          begin
            CutBranches(Mark);
            Pos := NewPos;
            PC := Instr.A;
          end
          else
            Ok := False;
        end;
      opLook:
        begin
          Mark := FTop;
          Behind := (Instr.B and 1) <> 0;
          Negative := (Instr.B and 2) <> 0;
          Found := False;
          if not Behind then
            Found := Run(PC + 1, Pos, NewPos)
          else
          begin
            FRegisters[Instr.E] := Pos;
            Start := Pos - Instr.C;
            Lowest := Pos - 2 * Instr.D;
            if Lowest < 1 then
              Lowest := 1;
            while (Start >= Lowest) and not Found do
            begin
              if not ((Start > 1) and (Ord(FInput[Start]) >= $DC00) and (Ord(FInput[Start]) <= $DFFF)
                and (Ord(FInput[Start - 1]) >= $D800) and (Ord(FInput[Start - 1]) <= $DBFF)) then
                Found := Run(PC + 1, Start, NewPos);
              Dec(Start);
            end;
          end;
          if Found = Negative then
          begin
            Unwind(Mark);
            Ok := False;
          end
          else
          begin
            CutBranches(Mark);
            PC := Instr.A;
          end;
        end;
      opSucceed:
        begin
          EndPos := Pos;
          Exit(True);
        end;
      opMatch:
        if FNotEmpty and (Pos = FMatchStart) then
          Ok := False
        else
        begin
          EndPos := Pos;
          Exit(True);
        end;
    end;
    if not Ok and not Backtrack(Base, PC, Pos) then
      Exit(False);
  end;
end;

{ The first match from StartPos on, the text ending before Limit; each start a character on from the last. }
function TRegExEngine.Search(const Input: string; StartPos, Limit: Integer; var Slots: TArray<Integer>): Boolean;
var
  Start, EndPos, I, Len: Integer;
begin
  FInput := Input;
  FEnd := Limit;
  FSearchStart := StartPos;
  FBacktracks := 0;
  SetLength(FSlots, 2 * (FGroupCount + 1));
  SetLength(FRegisters, FRegisterCount);
  Start := StartPos;
  Result := False;
  try
    while Start <= FEnd do
    begin
      for I := 0 to High(FSlots) do
        FSlots[I] := -1;
      for I := 0 to High(FRegisters) do
        FRegisters[I] := -1;
      FTop := 0;
      FMatchStart := Start;
      if Run(0, Start, EndPos) then
      begin
        FSlots[0] := Start;
        FSlots[1] := EndPos;
        Slots := Copy(FSlots);
        Exit(True);
      end;
      if FAnchored or (Start = FEnd) then
        Break;
      CodeAt(Start, Len);
      Inc(Start, Len);
    end;
  finally
    FInput := '';
  end;
end;

{ TGroupCollectionEnumerator }

function TGroupCollectionEnumerator.GetCurrent: TGroup;
begin
  Result := FList[FIndex];
end;

function TGroupCollectionEnumerator.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < System.Length(FList);
end;

{ TGroupCollection }

function TGroupCollection.GetCount: Integer;
begin
  Result := System.Length(FList);
end;

{ A group by its number, or by its name. }
function TGroupCollection.GetItem(const Index: Variant): TGroup;
var
  Number: Integer;
begin
  if VarIsStr(Index) then
  begin
    Number := -1;
    if FEngine <> nil then
      Number := FEngine.GroupNumber(VarToStr(Index));
    if Number < 0 then
      raise ERegularExpressionError.Create(Format(SRegExInvalidGroupName, [VarToStr(Index)]));
  end
  else if VarIsOrdinal(Index) then
  begin
    Number := Index;
    if (Number < 0) or (Number >= System.Length(FList)) then
      raise ERegularExpressionError.Create(Format(SRegExIndexOutOfBounds, [Number]));
  end
  else
    raise ERegularExpressionError.Create(SRegExInvalidIndexType);
  Result := FList[Number];
end;

function TGroupCollection.GetEnumerator: TGroupCollectionEnumerator;
begin
  Result.FList := FList;
  Result.FIndex := -1;
end;

{ A match made of a search's slots. }
function MakeMatch(const Engine: IRegExEngine; const Input: string; const Slots: TArray<Integer>; Found: Boolean;
  Limit: Integer): TMatch;
var
  I, Count, Len: Integer;
begin
  Count := Engine.GroupCount + 1;
  Result.FInput := Input;
  Result.FLimit := Limit;
  Result.FGroups.FEngine := Engine;
  SetLength(Result.FGroups.FList, Count);
  for I := 0 to Count - 1 do
  begin
    Result.FGroups.FList[I].FIndex := 0;
    Result.FGroups.FList[I].FLength := 0;
    Result.FGroups.FList[I].FSuccess := False;
    Result.FGroups.FList[I].FValue := '';
    if Found and (Slots[2 * I] >= 0) and (Slots[2 * I + 1] >= Slots[2 * I]) then
    begin
      Result.FGroups.FList[I].FIndex := Slots[2 * I];
      Result.FGroups.FList[I].FLength := Slots[2 * I + 1] - Slots[2 * I];
      Result.FGroups.FList[I].FSuccess := True;
      Result.FGroups.FList[I].FValue := Copy(Input, Slots[2 * I], Slots[2 * I + 1] - Slots[2 * I]);
    end;
  end;
  Result.FNext := 0;
  if Found then
  begin
    Result.FNext := Slots[1];
    if Slots[1] = Slots[0] then
    begin
      Len := 1;
      if (Slots[1] < Limit - 1) and (Ord(Input[Slots[1]]) >= $D800) and (Ord(Input[Slots[1]]) <= $DBFF) then
        Len := 2;
      Result.FNext := Slots[1] + Len;
    end;
  end;
end;

{ TMatch }

function TMatch.GetIndex: Integer;
begin
  if System.Length(FGroups.FList) = 0 then
    Result := 0
  else
    Result := FGroups.FList[0].FIndex;
end;

function TMatch.GetLength: Integer;
begin
  if System.Length(FGroups.FList) = 0 then
    Result := 0
  else
    Result := FGroups.FList[0].FLength;
end;

function TMatch.GetSuccess: Boolean;
begin
  Result := (System.Length(FGroups.FList) > 0) and FGroups.FList[0].FSuccess;
end;

function TMatch.GetValue: string;
begin
  if System.Length(FGroups.FList) = 0 then
    Result := ''
  else
    Result := FGroups.FList[0].FValue;
end;

{ The match after this one, from where this one ends (a character on where it is empty). }
function TMatch.NextMatch: TMatch;
var
  Slots: TArray<Integer>;
  Found: Boolean;
begin
  if not GetSuccess or (FGroups.FEngine = nil) then
    Exit(Self);
  Found := (FNext <= FLimit) and FGroups.FEngine.Search(FInput, FNext, FLimit, Slots);
  Result := MakeMatch(FGroups.FEngine, FInput, Slots, Found, FLimit);
end;

procedure AppendGroup(Builder: TStringBuilder; const M: TMatch; Number: Integer);
begin
  if (Number >= 0) and (Number < System.Length(M.FGroups.FList)) then
    Builder.Append(M.FGroups.FList[Number].FValue);
end;

procedure AppendNamedGroup(Builder: TStringBuilder; const M: TMatch; const Name: string);
var
  Number: Integer;
begin
  if TryStrToInt(Name, Number) then
    AppendGroup(Builder, M, Number)
  else if M.FGroups.FEngine <> nil then
    AppendGroup(Builder, M, M.FGroups.FEngine.GroupNumber(Name));
end;

{ A replacement's text for a match: $n, $&, and $ with a number or a name in braces the groups', $` the text before
  the match, $' the text after it, $_ the whole text, $$ a $; \n and \g<n> or \g<name> the groups' too, \\ a
  backslash. }
function ExpandReplacement(const M: TMatch; const Pattern: string): string;
var
  I, Number, Start, Len: Integer;
  Builder: TStringBuilder;
  C: Char;
begin
  Builder := TStringBuilder.Create;
  try
    Len := System.Length(Pattern);
    I := 1;
    while I <= Len do
    begin
      C := Pattern[I];
      if ((C = '$') or (C = '\')) and (I < Len) then
      begin
        Inc(I);
        if CharInSet(Pattern[I], ['0'..'9']) then
        begin
          Number := Ord(Pattern[I]) - Ord('0');
          if (I < Len) and CharInSet(Pattern[I + 1], ['0'..'9'])
            and (Number * 10 + Ord(Pattern[I + 1]) - Ord('0') < System.Length(M.FGroups.FList)) then
          begin
            Inc(I);
            Number := Number * 10 + Ord(Pattern[I]) - Ord('0');
          end;
          AppendGroup(Builder, M, Number);
          Inc(I);
          Continue;
        end;
        if C = '$' then
          case Pattern[I] of
            '$':
              Builder.Append('$');
            '&':
              AppendGroup(Builder, M, 0);
            '`':
              Builder.Append(Copy(M.FInput, 1, M.Index - 1));
            '''':
              Builder.Append(Copy(M.FInput, M.Index + M.Length, MaxInt));
            '_':
              Builder.Append(M.FInput);
            '{':
              begin
                Start := I + 1;
                while (I <= Len) and (Pattern[I] <> '}') do
                  Inc(I);
                AppendNamedGroup(Builder, M, Copy(Pattern, Start, I - Start));
              end;
          else
            Builder.Append('$').Append(Pattern[I]);
          end
        else
          case Pattern[I] of
            '\':
              Builder.Append('\');
            'g':
              if (I < Len) and (Pattern[I + 1] = '<') then
              begin
                Start := I + 2;
                I := Start;
                while (I <= Len) and (Pattern[I] <> '>') do
                  Inc(I);
                AppendNamedGroup(Builder, M, Copy(Pattern, Start, I - Start));
              end
              else
                Builder.Append('\g');
          else
            Builder.Append('\').Append(Pattern[I]);
          end;
        Inc(I);
      end
      else
      begin
        Builder.Append(C);
        Inc(I);
      end;
    end;
    Result := Builder.ToString;
  finally
    Builder.Free;
  end;
end;

function TMatch.Result(const Pattern: string): string;
begin
  Result := ExpandReplacement(Self, Pattern);
end;

{ TMatchCollectionEnumerator }

function TMatchCollectionEnumerator.GetCurrent: TMatch;
begin
  Result := FList[FIndex];
end;

function TMatchCollectionEnumerator.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex < System.Length(FList);
end;

{ TMatchCollection }

function TMatchCollection.GetCount: Integer;
begin
  Result := System.Length(FList);
end;

function TMatchCollection.GetItem(Index: Integer): TMatch;
begin
  if (Index < 0) or (Index >= System.Length(FList)) then
    raise ERegularExpressionError.Create(Format(SRegExIndexOutOfBounds, [Index]));
  Result := FList[Index];
end;

function TMatchCollection.GetEnumerator: TMatchCollectionEnumerator;
begin
  Result.FList := FList;
  Result.FIndex := -1;
end;

{ TRegEx }

constructor TRegEx.Create(const Pattern: string);
begin
  Create(Pattern, [roNotEmpty]);
end;

constructor TRegEx.Create(const Pattern: string; Options: TRegExOptions);
begin
  FEngine := TRegExEngine.Create(Pattern, Options);
end;

function TRegEx.Search(const Input: string; StartPos, Limit: Integer): TMatch;
var
  Slots: TArray<Integer>;
  Found: Boolean;
begin
  if StartPos < 1 then
    StartPos := 1;
  if Limit > System.Length(Input) + 1 then
    Limit := System.Length(Input) + 1;
  Found := (StartPos <= Limit) and FEngine.Search(Input, StartPos, Limit, Slots);
  Result := MakeMatch(FEngine, Input, Slots, Found, Limit);
end;

function TRegEx.IsMatch(const Input: string): Boolean;
begin
  Result := Search(Input, 1, System.Length(Input) + 1).Success;
end;

function TRegEx.IsMatch(const Input: string; StartPos: Integer): Boolean;
begin
  Result := Search(Input, StartPos, System.Length(Input) + 1).Success;
end;

class function TRegEx.IsMatch(const Input, Pattern: string): Boolean;
begin
  Result := TRegEx.Create(Pattern).IsMatch(Input);
end;

class function TRegEx.IsMatch(const Input, Pattern: string; Options: TRegExOptions): Boolean;
begin
  Result := TRegEx.Create(Pattern, Options).IsMatch(Input);
end;

{ The text with each of the pattern's special characters after a backslash, white space as its escape; * as .* and ?
  as . where UseWildCards. }
class function TRegEx.Escape(const Str: string; UseWildCards: Boolean): string;
var
  C: Char;
  Builder: TStringBuilder;
begin
  Builder := TStringBuilder.Create;
  try
    for C in Str do
      case C of
        '*':
          if UseWildCards then
            Builder.Append('.*')
          else
            Builder.Append('\*');
        '?':
          if UseWildCards then
            Builder.Append('.')
          else
            Builder.Append('\?');
        '\', '^', '$', '.', '|', '+', '(', ')', '[', ']', '{', '}', '#', ' ':
          Builder.Append('\').Append(C);
        #9:
          Builder.Append('\t');
        #10:
          Builder.Append('\n');
        #12:
          Builder.Append('\f');
        #13:
          Builder.Append('\r');
      else
        Builder.Append(C);
      end;
    Result := Builder.ToString;
  finally
    Builder.Free;
  end;
end;

function TRegEx.Match(const Input: string): TMatch;
begin
  Result := Search(Input, 1, System.Length(Input) + 1);
end;

function TRegEx.Match(const Input: string; StartPos: Integer): TMatch;
begin
  Result := Search(Input, StartPos, System.Length(Input) + 1);
end;

{ A match in the Length characters from StartPos, its indexes the whole text's. }
function TRegEx.Match(const Input: string; StartPos, Length: Integer): TMatch;
begin
  Result := Search(Input, StartPos, StartPos + Length);
end;

class function TRegEx.Match(const Input, Pattern: string): TMatch;
begin
  Result := TRegEx.Create(Pattern).Match(Input);
end;

class function TRegEx.Match(const Input, Pattern: string; Options: TRegExOptions): TMatch;
begin
  Result := TRegEx.Create(Pattern, Options).Match(Input);
end;

function TRegEx.Matches(const Input: string): TMatchCollection;
begin
  Result := Matches(Input, 1);
end;

function TRegEx.Matches(const Input: string; StartPos: Integer): TMatchCollection;
var
  M: TMatch;
  Count: Integer;
begin
  Count := 0;
  Result.FList := nil;
  M := Search(Input, StartPos, System.Length(Input) + 1);
  while M.Success do
  begin
    if Count = System.Length(Result.FList) then
      SetLength(Result.FList, Count * 2 + 4);
    Result.FList[Count] := M;
    Inc(Count);
    M := M.NextMatch;
  end;
  SetLength(Result.FList, Count);
end;

class function TRegEx.Matches(const Input, Pattern: string): TMatchCollection;
begin
  Result := TRegEx.Create(Pattern).Matches(Input);
end;

class function TRegEx.Matches(const Input, Pattern: string; Options: TRegExOptions): TMatchCollection;
begin
  Result := TRegEx.Create(Pattern, Options).Matches(Input);
end;

{ The text with its first Count matches (each where Count is negative) replaced by the replacement's text for each,
  or by what the evaluator gives where it is assigned. }
function ReplaceMatches(const R: TRegEx; const Input, Replacement: string; Evaluator: TMatchEvaluator; Count: Integer): string;
var
  M: TMatch;
  Builder: TStringBuilder;
  Last, Done: Integer;
begin
  Builder := TStringBuilder.Create;
  try
    Last := 1;
    Done := 0;
    M := R.Match(Input);
    while M.Success and ((Count < 0) or (Done < Count)) do
    begin
      Builder.Append(Copy(Input, Last, M.Index - Last));
      if Assigned(Evaluator) then
        Builder.Append(Evaluator(M))
      else
        Builder.Append(M.Result(Replacement));
      Last := M.Index + M.Length;
      Inc(Done);
      M := M.NextMatch;
    end;
    Builder.Append(Copy(Input, Last, MaxInt));
    Result := Builder.ToString;
  finally
    Builder.Free;
  end;
end;

function TRegEx.Replace(const Input, Replacement: string): string;
begin
  Result := ReplaceMatches(Self, Input, Replacement, nil, -1);
end;

function TRegEx.Replace(const Input: string; Evaluator: TMatchEvaluator): string;
begin
  Result := ReplaceMatches(Self, Input, '', Evaluator, -1);
end;

function TRegEx.Replace(const Input, Replacement: string; Count: Integer): string;
begin
  Result := ReplaceMatches(Self, Input, Replacement, nil, Count);
end;

function TRegEx.Replace(const Input: string; Evaluator: TMatchEvaluator; Count: Integer): string;
begin
  Result := ReplaceMatches(Self, Input, '', Evaluator, Count);
end;

class function TRegEx.Replace(const Input, Pattern, Replacement: string): string;
begin
  Result := TRegEx.Create(Pattern).Replace(Input, Replacement);
end;

class function TRegEx.Replace(const Input, Pattern: string; Evaluator: TMatchEvaluator): string;
begin
  Result := TRegEx.Create(Pattern).Replace(Input, Evaluator);
end;

class function TRegEx.Replace(const Input, Pattern, Replacement: string; Options: TRegExOptions): string;
begin
  Result := TRegEx.Create(Pattern, Options).Replace(Input, Replacement);
end;

class function TRegEx.Replace(const Input, Pattern: string; Evaluator: TMatchEvaluator; Options: TRegExOptions): string;
begin
  Result := TRegEx.Create(Pattern, Options).Replace(Input, Evaluator);
end;

function TRegEx.Split(const Input: string): TArray<string>;
begin
  Result := Split(Input, 0, 1);
end;

function TRegEx.Split(const Input: string; Count: Integer): TArray<string>;
begin
  Result := Split(Input, Count, 1);
end;

{ The text's pieces between the matches from StartPos on, each match's groups that took part among them, as .NET's
  Split gives them; at most Count pieces where Count is positive, the last the rest of the text. }
function TRegEx.Split(const Input: string; Count, StartPos: Integer): TArray<string>;
var
  M: TMatch;
  Pieces, I: Integer;
  Last: Integer;

  procedure Add(const Piece: string);
  begin
    if Pieces = System.Length(Result) then
      SetLength(Result, Pieces * 2 + 4);
    Result[Pieces] := Piece;
    Inc(Pieces);
  end;

begin
  Result := nil;
  Pieces := 0;
  Last := 1;
  if Count <> 1 then
  begin
    M := Match(Input, StartPos);
    while M.Success do
    begin
      Add(Copy(Input, Last, M.Index - Last));
      for I := 1 to M.Groups.Count - 1 do
        if M.Groups.FList[I].FSuccess then
          Add(M.Groups.FList[I].FValue);
      Last := M.Index + M.Length;
      if (Count > 0) and (Pieces >= Count - 1) then
        Break;
      M := M.NextMatch;
    end;
  end;
  Add(Copy(Input, Last, MaxInt));
  SetLength(Result, Pieces);
end;

class function TRegEx.Split(const Input, Pattern: string): TArray<string>;
begin
  Result := TRegEx.Create(Pattern).Split(Input);
end;

class function TRegEx.Split(const Input, Pattern: string; Options: TRegExOptions): TArray<string>;
begin
  Result := TRegEx.Create(Pattern, Options).Split(Input);
end;

end.

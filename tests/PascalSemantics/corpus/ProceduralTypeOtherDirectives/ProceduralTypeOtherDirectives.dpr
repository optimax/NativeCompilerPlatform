program ProceduralTypeOtherDirectives;
{ A procedural type's other directives as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Procedural Type's Other
  Directives, as dcc64"): far, near, export, assembler and overload taken as a convention is, far and near after a
  semicolon too; any other name there, a routine's directive too, E2070 as written, skipped, the directives read on, on
  the next line too; of without object "'OBJECT' expected", a name or a semicolon after it skipped in object's place; a
  name after library and other hints E1030 as written, of after them "';' expected"; a string after experimental "';'
  expected", by the rule for errors close together; the same in a variable's and a field's type, absolute an unknown
  directive there. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TFar = procedure far;
  TNear = procedure(X: Integer) near;
  TExport = function: Integer export;
  TAssembler = procedure assembler;
  TOverload = procedure overload;
  TMany = procedure far near export assembler;
  TFarOf = procedure far cdecl of object near;
  TSemiFar = procedure; far;
  TSemiNear = procedure stdcall; near;
  TSemiBoth = procedure; far stdcall;
  TSemiFarEquals = procedure; far = Byte;
  TVirtual = procedure virtual;
  TForward = procedure forward;
  TStatic = procedure static;
  TAbstract = procedure abstract;
  TMessage = procedure message 5;
  TDispId = procedure dispid 3;
  TReintroduce = procedure reintroduce;
  TFinal = function: Integer final;
  TDelayed = procedure delayed;
  TDynamic = procedure(X: Integer) dynamic;
  TOverride = procedure of object override;
  TName = procedure Foo;
  TNames = procedure Foo          Bar;
  TVirtualStdCall = procedure virtual stdcall;
  TMessageSum = procedure message          5 + 1;
  TNextLine = procedure
    TSkipped = Byte;
  TOfName = procedure of TObject stdcall;
  TOfSemicolon = procedure of;
    Directive;
  TOfNumber = procedure of 5;
  TOfTwice = procedure of TObject          of object;
  TOfObjectTwice = procedure of object          of object;
  TLibraryName = procedure library Foo;
  TLibraryNames = procedure library Foo          Bar;
  TLibraryOf = procedure library of object;
  TLibraryNext = procedure library
    TDeclared = Byte;
  TExperimentalString = procedure experimental 'x';
  TPlatformString = procedure platform 'x';
  TDeprecatedStrings = procedure deprecated 'x' 'y';
  TIntegerPlatform = Integer platform Foo;
  TIntegerNumber = Integer 5;
  TLast = Byte;

var
  VFar: procedure far;
  VVirtual: procedure virtual;
  VAbsolute: procedure absolute VFar;
  VOf: procedure of TObject;
  VExperimental: procedure experimental 'x';
  VSemiFar: procedure; far;

type
  TRecord = record
    FVirtual: procedure virtual;
    FNear: procedure; near;
    FNumber: procedure of object          5;
  end;

var
  R: TRecord;
  D: TDeclared;
  L: TLast;

type
  TExternal = procedure external;

begin
  VFar := nil;
  VVirtual := nil;
  VAbsolute := nil;
  VOf := nil;
  VExperimental := nil;
  VSemiFar := nil;
  R.FVirtual := nil;
  D := 1;
  L := 2;
  WriteLn(D, L, SizeOf(TFar), Assigned(R.FNear));
end.

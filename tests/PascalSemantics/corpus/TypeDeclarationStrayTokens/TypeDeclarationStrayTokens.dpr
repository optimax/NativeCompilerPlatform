program TypeDeclarationStrayTokens;
{ A type's declaration's stray tokens as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Type Declaration's Stray
  Tokens and a Procedural Type's Last Directives, as dcc64"): a name after a type E1030 as written, with or without hints,
  the name the next declaration's, its = wanted after it and its type read, by the rule for errors close together; after
  a pointer, an array, a class reference or a type after type "';' expected" there, a hint too; a record's end takes any
  name besides its hints; a missing = skips the tokens that start no type, an = after them taken; a parenthesis after a
  type's name that is no AnsiString after type "';' expected"; a deprecated's message one string. Written for these
  checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TPlain = Integer Named;
  TNamedUse = Named;
  THinted = Integer platform Second          Third;
  TAfterLine = Integer
  TNext = Byte;
  TPointer = ^Integer platform;
  TArray = array of Integer Stray;
  TDistinct = type Integer experimental;
  TRecord = record X: Byte; end Skipped platform;
  TRecordString = record end Skipped 'x';
  TParen = Integer (5);
  TAnsiParen = AnsiString(1252);
  TWideParen = type WideString(1252);
  TCodePage = type AnsiString(1252);
  TMessage = Integer deprecated 'old'          'older';
  TMessagePlus = Integer deprecated 'old' + 'older';
  TMissing of          Integer Fourth;
  TMissingEquals > = Byte;
  TOfObject = Integer Fifth of          object X: Byte; end;
  TChain = Integer Sixth Seventh          Eighth          Ninth;
  TLast = Byte;

var
  N: TNamedUse;
  P: TPointer;
  M: TMessage;
  R: TRecord;
  L: TLast;
  B: Byte;
  S: Fourth;
begin
  N := 1;
  P := nil;
  M := 2;
  R.X := 3;
  L := 4;
  B := 5;
  S := 6;
  WriteLn(N, M, R.X, L, B, S, P = nil);
end.

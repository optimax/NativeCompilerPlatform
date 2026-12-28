unit Corpus.Types;
{ Every type form of Delphi 13 (TO-DO-PAS "Aster: The Parser"). Written for these checks. }

interface

uses
  System.Classes;

type
  // Enumerations and subranges.
  TSuit = (Clubs, Diamonds, Hearts, Spades);
  TLevel = (Low = 1, Middle = 5, High = 10);
  TRedSuit = Diamonds..Hearts;
  TPercent = 0..100;
  TLetter = 'A'..'Z';
  TOffset = -128..127;
  TWide = Low(Integer) div 2..High(Integer) div 2;
  TScoped = TSuit.Clubs..TSuit.Hearts;

  // Sets.
  TSuits = set of TSuit;
  TBits = set of 0..7;
  TChars = set of AnsiChar;
  TInline = set of (First, Second);

  // Arrays.
  TMatrix = array[0..2, 0..2] of Double;
  TBoard = array[TSuit, Boolean] of Integer;
  TPacked = packed array[1..16] of Byte;
  TNumbers = array of Integer;
  TGrid = array of array of Char;
  TNames = TArray<string>;

  // Strings and distinct types.
  TShort = string[31];
  TLatin = type AnsiString(1252);
  TPath = type string;
  TCount = type Integer;

  // Pointers and files.
  PCount = ^TCount;
  PPoint = ^TPoint;
  TData = file of Byte;
  TRaw = file;

  // Procedural types.
  TNotify = procedure(Sender: TObject) of object;
  TCompare = function(const A, B: Integer): Integer;
  TStdCall = function(Handle: NativeUInt): Boolean; stdcall;
  TMethodCall = procedure of object; register;
  TFunc2 = reference to function(const X: Double): Double;
  TProc2 = reference to procedure;
  TVarArgs = function(Format: PAnsiChar): Integer; cdecl varargs;
  TCdeclMethod = procedure(Sender: TObject) cdecl of object;
  TStdCallMethod = function(Handle: NativeUInt): Boolean stdcall of object;
  TConventionsMethod = procedure cdecl stdcall of object; register;

  // Records.
  TPoint = record
    X, Y: Integer;
  end;

  TPair = packed record
    Key: string;
    Value: Variant
  end;

  // Delphi 13's alignment of a record.
  TVector = record
    Low, High: Int64;
  end align 16;

  TEntry = record
    Next: Pointer;
  end align(16);

  TShape = record
    Name: string;
    case Kind: Byte of
      0: (Radius: Double);
      1: (Width, Height: Double);
      2: (Points: array[0..3] of TPoint;
          case Closed: Boolean of
            True: (Area: Double);
            False: ());
  end;

  TWord = record
    case Integer of
      0: (Value: Word);
      1: (Lo, Hi: Byte);
  end;

  // Class references and old-style objects.
  TComponentClass = class of TComponent;

  TCounter = object
    Count: Integer;
    procedure Reset;
  end;

implementation

procedure TCounter.Reset;
begin
  Count := 0;
end;

end.

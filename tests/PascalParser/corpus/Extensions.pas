unit Corpus.Extensions;
{ Native Pascal's extensions to Delphi 13, the dialect document's section 3 (TO-DO-PAS "Aster: The Parser").
  Written for these checks. }

interface

uses
  System.SysUtils;

// Generic routines outside classes.
function Max<T>(const A, B: T): T;
procedure Swap<T>(var A, B: T);

type
  // Helpers without the limit of one per type: each one's methods are visible.
  TStringHelper1 = record helper for string
    function Twice: string;
  end;
  TStringHelper2 = record helper for string
    function Shout: string;
  end;

  // Generic interface methods and generic virtual methods.
  IConverter = interface
    function Convert<T>(const Value: string): T;
  end;
  TBase = class
    function Make<T: class, constructor>: T; virtual;
  end;

procedure Handle(const Code: string);

implementation

function Max<T>(const A, B: T): T;
begin
  Result := if A > B then A else B;
end;

procedure Swap<T>(var A, B: T);
var
  Temp: T;
begin
  Temp := A;
  A := B;
  B := Temp;
end;

function TStringHelper1.Twice: string;
begin
  Result := Self + Self;
end;

function TStringHelper2.Shout: string;
begin
  Result := UpperCase(Self) + '!';
end;

function TBase.Make<T>: T;
begin
  Result := T.Create;
end;

procedure Handle(const Code: string);
begin
  // try … except … finally … end.
  try
    // case over strings.
    case Code of
      'start': WriteLn('starting');
      'stop', 'halt': WriteLn('stopping');
    else
      raise EArgumentException.Create(Code);
    end;
  except
    // Exception filters.
    on E: EArgumentException when E.Message <> '' do
      WriteLn('bad: ', E.Message);
    on E: Exception when (E is EAbort) or (E is EOperationCancelled) do
      ;
  finally
    WriteLn('done');
  end;
  WriteLn(Max<Integer>(1, 2), ' ', Code.Twice.Shout);
end;

end.

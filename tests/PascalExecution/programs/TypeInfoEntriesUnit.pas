unit TypeInfoEntriesUnit;

{ The unit of tests\PascalExecution's TypeInfoEntries (TO-DO-PAS "Native Pascal: Type Information Through the Module's Type
  Entries"): types of its interface, whose entries of type information its code writes and a program's type facts reach, an
  enumeration of given values among them, which has none; a generic class that describes its type argument; and types of its
  implementation given as type arguments in its own code, whose entries its code writes too. }

interface

uses
  System.SysUtils, System.TypInfo;

type
  TShade = (Light, Dark);
  TGiven = (gOne = 1, gFive = 5);
  TCount = type Integer;
  TPoint = record
    X, Y: Integer;
  end;
  TShades = set of TShade;
  {$M+}
  TAnimal = class
  private
    FName: string;
    FShade: TShade;
  published
    property Name: string read FName write FName;
    property Shade: TShade read FShade write FShade;
  end;
  {$M-}
  TDog = class(TAnimal)
  end;
  TBox<T> = class
    class function Describe: string;
  end;

function DescribeHidden: string;

implementation

type
  THidden = (hA, hB, hC);
  THiddenRec = record
    A: Integer;
  end;

class function TBox<T>.Describe: string;
var
  P: PTypeInfo;
begin
  P := TypeInfo(T);
  if P = nil then
    Result := 'nil ' + IntToStr(Ord(GetTypeKind(T)))
  else
    Result := string(P^.Name) + ' ' + IntToStr(Ord(P^.Kind)) + ' ' + IntToStr(Ord(GetTypeKind(T)));
end;

function DescribeHidden: string;
begin
  Result := TBox<THidden>.Describe + ' / ' + TBox<THiddenRec>.Describe;
end;

end.

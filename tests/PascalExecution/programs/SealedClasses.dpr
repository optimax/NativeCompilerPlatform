program SealedClasses;

{ Delphi's sealed classes as HNIR's sealed classes (TO-DO-PAS "Native Pascal: Delphi's sealed Classes as HNIR's Sealed
  Classes"): is, as and on E: with a class declared sealed, its objects and its ancestors' and siblings', nil, an object
  held as TObject, a class reference, a sealed class's override of a virtual method, a sealed generic class's instances
  and a sealed exception class among handlers, each test one comparison of the object's class, as dcc64 37.0 answers
  them. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TBase = class
    function Name: string; virtual;
  end;

  TSealed = class sealed(TBase)
    function Name: string; override;
  end;

  TOther = class(TBase)
  end;

  TBox<T> = class sealed
    Value: T;
  end;

  ESealed = class sealed(Exception);

  EOther = class(Exception);

function TBase.Name: string;
begin
  Result := 'base';
end;

function TSealed.Name: string;
begin
  Result := 'sealed';
end;

procedure Test(const Title: string; O: TObject);
var
  S: TSealed;
begin
  WriteLn(Title, ': is TSealed ', O is TSealed, ', is TBase ', O is TBase, ', is TObject ', O is TObject);
  try
    S := O as TSealed;
    if S = nil then
      WriteLn('  as TSealed: nil')
    else
      WriteLn('  as TSealed: ', S.Name);
  except
    on E: EInvalidCast do
      WriteLn('  as TSealed: ', E.ClassName, ': ', E.Message);
  end;
end;

procedure Box(O: TObject);
var
  B: TBox<Integer>;
begin
  WriteLn('box: is TBox<Integer> ', O is TBox<Integer>, ', is TBox<string> ', O is TBox<string>);
  try
    B := O as TBox<Integer>;
    WriteLn('  as TBox<Integer>: ', B.Value);
  except
    on E: EInvalidCast do
      WriteLn('  as TBox<Integer>: ', E.ClassName);
  end;
end;

procedure Raised(E: Exception);
begin
  try
    try
      raise E;
    except
      on X: ESealed do
        WriteLn('  on ESealed: ', X.Message);
      on X: EOther do
        WriteLn('  on EOther: ', X.Message);
    end;
  except
    on X: Exception do
      WriteLn('  outer on Exception: ', X.ClassName, ': ', X.Message);
  end;
end;

var
  Sealed: TSealed;
  Base: TBase;
  Other: TOther;
  IntBox: TBox<Integer>;
  StrBox: TBox<string>;
  Held: TObject;
  C: TClass;

begin
  Sealed := TSealed.Create;
  Base := TBase.Create;
  Other := TOther.Create;
  Test('sealed', Sealed);
  Test('base', Base);
  Test('other', Other);
  Test('nil', nil);
  Held := Sealed;
  WriteLn('held: is TSealed ', Held is TSealed, ', Name ', TBase(Held).Name, ', (Held as TBase).Name ', (Held as TBase).Name);
  Base.Free;
  Base := Sealed;
  WriteLn('base variable: is TSealed ', Base is TSealed, ', Name ', Base.Name);
  C := Sealed.ClassType;
  WriteLn('class: ', C.ClassName, ', = TSealed ', C = TSealed, ', InheritsFrom(TSealed) ', C.InheritsFrom(TSealed), ', InheritsFrom(TBase) ',
    C.InheritsFrom(TBase), ', TOther.InheritsFrom(TSealed) ', TOther.InheritsFrom(TSealed));
  IntBox := TBox<Integer>.Create;
  StrBox := TBox<string>.Create;
  Box(IntBox);
  Box(StrBox);
  WriteLn('raise ESealed');
  Raised(ESealed.Create('sealed one'));
  WriteLn('raise EOther');
  Raised(EOther.Create('other one'));
  WriteLn('raise Exception');
  Raised(Exception.Create('plain one'));
  Sealed.Free;
  Other.Free;
  StrBox.Free;
  IntBox.Free;
  WriteLn('done');
end.

(* Output:
sealed: is TSealed TRUE, is TBase TRUE, is TObject TRUE
  as TSealed: sealed
base: is TSealed FALSE, is TBase TRUE, is TObject TRUE
  as TSealed: EInvalidCast: Invalid class typecast
other: is TSealed FALSE, is TBase TRUE, is TObject TRUE
  as TSealed: EInvalidCast: Invalid class typecast
nil: is TSealed FALSE, is TBase FALSE, is TObject FALSE
  as TSealed: nil
held: is TSealed TRUE, Name sealed, (Held as TBase).Name sealed
base variable: is TSealed TRUE, Name sealed
class: TSealed, = TSealed TRUE, InheritsFrom(TSealed) TRUE, InheritsFrom(TBase) TRUE, TOther.InheritsFrom(TSealed) FALSE
box: is TBox<Integer> TRUE, is TBox<string> FALSE
  as TBox<Integer>: 0
box: is TBox<Integer> FALSE, is TBox<string> TRUE
  as TBox<Integer>: EInvalidCast
raise ESealed
  on ESealed: sealed one
raise EOther
  on EOther: other one
raise Exception
  outer on Exception: Exception: plain one
done
*)

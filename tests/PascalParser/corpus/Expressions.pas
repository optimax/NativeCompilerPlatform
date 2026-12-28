unit Corpus.Expressions;
{ Every expression, with Delphi's precedence (TO-DO-PAS "Aster: The Parser"). Written for these checks. }

interface

function Evaluate(A, B: Integer; const S: string): Integer;

implementation

uses
  System.SysUtils, System.Classes, System.Generics.Collections, System.Generics.Defaults;

type
  TFlag = (fA, fB, fC);
  TFlags = set of TFlag;

function Evaluate(A, B: Integer; const S: string): Integer;
var
  Flags: TFlags;
  Ok: Boolean;
  R: Double;
  P: Pointer;
  Obj: TObject;
  List: TList<Integer>;
  Map: TDictionary<string, TList<Integer>>;
  Square: TFunc<Integer, Integer>;
  Hex, Bin, Big: Int64;
  C: Char;
  T: string;
begin
  // Arithmetic and precedence.
  Result := A + B * 2 - (A - B) div 3 mod 4;
  R := A / B + 1.5e-3 * -A;
  Result := Result shl 2 or (Result shr 1) xor $0F and not B;
  Ok := (A > B) and (A <> 0) or not (B >= 10) and (A <= B);
  Ok := A = B;
  Hex := $7FFF_FFFF;
  Bin := %1011;
  Big := 1_000_000_000;
  C := #65;

  // Sets.
  Flags := [fA, fC];
  Flags := Flags + [fB] - [] * [fA..fC];
  Ok := fA in Flags;
  Ok := fB not in Flags;
  Ok := Ord(S[1]) in [Ord('0')..Ord('9'), 95];

  // Typecasts, is and as, pointers.
  Obj := TObject.Create;
  Ok := Obj is TComponent;
  Ok := Obj is not TComponent;
  Ok := (Obj as TComponent) <> nil;
  P := @Result;
  Result := PInteger(P)^;
  P := Pointer(NativeInt(P) + SizeOf(Integer));
  Result := Integer(fB) + Length(string(S)) + Ord(AnsiChar('x'));

  // Generics, and comparisons that look like them.
  List := TList<Integer>.Create;
  Map := TDictionary<string, TList<Integer>>.Create;
  Map.Add(S, List);
  List.Sort(TComparer<Integer>.Default);
  Result := Default(Integer) + SizeOf(TArray<Byte>);
  Ok := A < B;
  Ok := (A < B) = (B > A);

  // Anonymous methods.
  Square :=
    function(X: Integer): Integer
    begin
      Result := X * X;
    end;
  Result := Square(Result);
  TThread.Queue(nil,
    procedure
    var
      Local: Integer;
    begin
      Local := 0;
      WriteLn(Local);
    end);

  // Delphi 13's conditional expression.
  Result := if A > B then A else B;
  T := 'sign: ' + (if A < 0 then '-' else '+');

  // Strings, and Delphi 12's multiline strings.
  T := 'It''s ' + S + #13#10 + 'end'#0;
  T := Format('%d of %d', [A, B]);
  T := T + Chr(10) + T[Length(T)] + Copy(T, 2, 3);
  T := '''
    A multiline string
    of two lines
    ''';

  // Members, indexes, calls with widths.
  List.Items[0] := List.Count;
  Result := List.Items[List.Count - 1] + List[0];
  Result := Map[S].Count;
  Write(A:4, R:10:3);
  List.Free;
  FreeAndNil(Map);
end;

end.

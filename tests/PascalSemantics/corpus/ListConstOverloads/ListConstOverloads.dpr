program ListConstOverloads;
{ A bracketed list among overloads of an array of const and an open array of another type, as dcc64 37.0 ranks it
  (TO-DO-PAS "Native Pascal: A Bracketed List Among Overloads of array of const as dcc64", its probes): each array of
  const's overload gives a string, each open array's a Boolean, so that a call given to a Boolean is E2010 where it
  takes the array of const's. A list of one element of the open array's element type takes the open array's ([I] of
  an Integer, [L] an Int64, [D] a Double, [C] a Char, [V] a Variant, [O] an object, [P] a PChar, an Integer's typecast);
  a Byte's typecast to an array of Integer and a string constant to an array of PChar are E2251; a real constant to an
  array of Extended, and an element of another type that converts, take the array of const's. Written for these checks. }
{$APPTYPE CONSOLE}

type
  TObj = class end;

function KI(const A: array of const): string; overload; begin Result := 'const'; end;
function KI(const A: array of Integer): Boolean; overload; begin Result := True; end;
function KL(const A: array of const): string; overload; begin Result := 'const'; end;
function KL(const A: array of Int64): Boolean; overload; begin Result := True; end;
function KD(const A: array of const): string; overload; begin Result := 'const'; end;
function KD(const A: array of Double): Boolean; overload; begin Result := True; end;
function KX(const A: array of const): string; overload; begin Result := 'const'; end;
function KX(const A: array of Extended): Boolean; overload; begin Result := True; end;
function KC(const A: array of const): string; overload; begin Result := 'const'; end;
function KC(const A: array of Char): Boolean; overload; begin Result := True; end;
function KV(const A: array of const): string; overload; begin Result := 'const'; end;
function KV(const A: array of Variant): Boolean; overload; begin Result := True; end;
function KO(const A: array of const): string; overload; begin Result := 'const'; end;
function KO(const A: array of TObj): Boolean; overload; begin Result := True; end;
function KP(const A: array of const): string; overload; begin Result := 'const'; end;
function KP(const A: array of PChar): Boolean; overload; begin Result := True; end;

var
  B: Boolean;
  I: Integer;
  L: Int64;
  D: Double;
  C: Char;
  V: Variant;
  O: TObj;
  P: PChar;
  W: Word;

begin
  I := 1; L := 2; D := 3; C := 'c'; V := 4; O := nil; P := 'p'; W := 5;
  B := KI([I]);
  B := KL([L]);
  B := KD([D]);
  B := KC([C]);
  B := KV([V]);
  B := KO([O]);
  B := KP([P]);
  B := KI([Integer(1)]);
  B := KI([Byte(1)]);
  B := KP(['ab']);
  B := KX([1.5]);
  B := KD([1.5]);
  B := KI([W]);
  B := KL([I]);
  B := KD([I]);
  B := KI([I, I]);
  B := KI([I, W]);
  B := KI([1]);
  B := KC(['c']);
  B := KV([I]);
  Writeln(B);
end.

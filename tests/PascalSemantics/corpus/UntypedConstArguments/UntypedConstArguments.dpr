program UntypedConstArguments;

{ What an untyped const parameter takes, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2036 for an Expression Given
  to an Untyped Const Parameter"): a variable, a field, an element, a character of a string, a dereferenced pointer, a
  parameter, a const one too, a typed constant, a string constant of more than one character, a set constant, a routine's
  name, a property a field reads, a variable's typecast to a type of its size or, of an integer of 4 bytes at most or a
  pointer, to a narrower ordinal; E2036 for any other value: an operator's, a number's, a character's, an enumeration's
  or a Boolean's constant, nil, an address, a call, a method's name, a property a method reads, a class's name, a typecast
  that widens a value or converts it, an as. }

{$APPTYPE CONSOLE}

type
  TE = (eA, eB);
  TSet = set of 0..7;
  TObj = class
    FF: Integer;
    function G: Integer;
    class function CF: Integer;
    property PF: Integer read FF;
    property PM: Integer read G;
  end;
  TObjClass = class of TObj;
  TRec = record
    X: Integer;
  end;

function TObj.G: Integer; begin Result := 1 end;
class function TObj.CF: Integer; begin Result := 2 end;

const
  KI = 5;
  KR = 1.5;
  KC = 'c';
  KS = 'str';
  KB = True;
  KE = eB;
  KSet = [1, 2];
  KT: Integer = 7;
  KTR: TRec = (X: 1);

procedure C(const X); begin end;
function F: Integer; begin Result := 3 end;
procedure PP; begin end;

procedure Q(const A: Integer; B: Integer; var V: Integer);
begin
  C(A);
  C(B);
  C(V);
end;

var
  I: Integer;
  I64: Int64;
  W: Word;
  Ch: Char;
  B: Byte;
  P: Pointer;
  PI: PInteger;
  S: string;
  O: TObj;
  Cl: TObjClass;
  R: TRec;
  Arr: array[0..3] of Integer;
  E: TE;
  St: TSet;
begin
  O := TObj.Create;
  Cl := TObj;
  PI := @I;
  C(I);
  C(R.X);
  C(Arr[1]);
  C(S[1]);
  C(PI^);
  C(KT);
  C(KTR);
  C('abc');
  C(KS);
  C([1, 2]);
  C([]);
  C(KSet);
  C(F);
  C(PP);
  C(O.PF);
  C(O);
  C(Cl);
  C(St);
  C(E);
  C(Cardinal(I));
  C(Byte(I));
  C(SmallInt(I));
  C(Byte(W));
  C(Char(W));
  C(Word(Ch));
  C(Integer(P));
  C(NativeInt(P));
  C(I + 1);
  C(-I);
  C(not KB);
  C(KI);
  C(5);
  C(KR);
  C(1.5);
  C(KC);
  C('a');
  C(#65);
  C(KB);
  C(KE);
  C(nil);
  C(@I);
  C(F());
  C(Chr(65));
  C(Ord(Ch));
  C(Copy(S, 1, 1));
  C(Length(S));
  C(SizeOf(I));
  C(O.G);
  C(O.CF);
  C(TObj.CF);
  C(O.PM);
  C(TObj);
  C(O.ClassType);
  C(Int64(I));
  C(Integer(W));
  C(Integer(Ch));
  C(Pointer(I));
  C(Integer(I64));
  C(Boolean(I));
  C(Single(I));
  C(Double(I64));
  C(TObj(nil));
  C(Integer(I + 1));
  C(O as TObj);
  C('ab' + 'c');
  C(KS + KS);
  C([I]);
  C([1..3]);
  Q(1, 2, I);
end.

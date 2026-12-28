program ClassReferenceTypeIs;
{ is and as with a class reference type's name, and with a distinct class type (TO-DO-PAS "Native Pascal: is and as With a
  Class Reference Type's Name, as dcc64"): a class reference type's name is its class's, an alias's too (A is TAK, A as
  TBK), nil is none and as nil, a failed as EInvalidCast; a distinct class type (TDistinct = type TA) is its original's
  class at run time, as dcc64 37.0's: an object of TA or of a descendant is TDistinct, TDistinct.ClassName is 'TA' and
  its parent TA's, and a class declared from it descends from TA. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TX = class
    function Name: string; virtual;
  end;
  TA = class(TX)
    function Name: string; override;
  end;
  TB = class(TA)
    function Name: string; override;
  end;
  TC = class(TA) end;
  TXK = class of TX;
  TAK = class of TA;
  TBK = class of TB;
  TCK = class of TC;
  TBKK = TBK;
  TDistinct = type TA;
  TDK = class of TDistinct;
  TDD = class(TDistinct)
    function Name: string; override;
  end;

function TX.Name: string;
begin
  Result := 'x';
end;

function TA.Name: string;
begin
  Result := 'a';
end;

function TB.Name: string;
begin
  Result := 'b';
end;

function TDD.Name: string;
begin
  Result := 'dd';
end;

var
  X: TX;
  A: TA;
  O: TObject;
  Di: TDistinct;
  DD: TDD;
  N: TA;
begin
  A := TB.Create;
  O := A;
  X := TA.Create;
  N := nil;
  WriteLn(A is TAK, ' ', A is TBK, ' ', A is TCK, ' ', A is TBKK, ' ', O is TXK, ' ', O is TCK, ' ', X is TBK);
  WriteLn(N is TAK, ' ', (N as TBK) = nil);
  WriteLn((A as TBK).Name, ' ', (O as TAK).Name, ' ', (O as TXK).Name, ' ', (X as TAK).Name, ' ', (A as TBKK).ClassName);
  try
    WriteLn((A as TCK).Name);
  except
    on E: EInvalidCast do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    WriteLn((X as TBK).Name);
  except
    on E: EInvalidCast do
      WriteLn(E.ClassName);
  end;
  if not (X is TBK) and (X is TAK) then
    WriteLn('X is a TA');

  Di := nil;
  WriteLn(Di is TX, ' ', Di is TObject, ' ', O is TDistinct, ' ', O is TDK, ' ', X is TDistinct);
  WriteLn(TDistinct.ClassName, ' ', TDistinct.ClassParent.ClassName, ' ', TDistinct.InheritsFrom(TA), ' ',
    TDistinct.InheritsFrom(TX));
  DD := TDD.Create;
  O := DD;
  Di := DD;
  WriteLn(TDD.ClassParent.ClassName, ' ', O is TA, ' ', O is TDistinct, ' ', Di.Name, ' ', (O as TDistinct).Name, ' ',
    Di is TDD);
  DD.Free;
  A.Free;
  X.Free;
end.

(* Output:
TRUE TRUE FALSE TRUE TRUE FALSE FALSE
FALSE TRUE
b b b a TB
EInvalidCast: Invalid class typecast
EInvalidCast
X is a TA
FALSE FALSE TRUE TRUE TRUE
TA TX TRUE TRUE
TA TRUE TRUE dd dd TRUE
*)

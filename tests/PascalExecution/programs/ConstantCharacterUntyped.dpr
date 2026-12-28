program ConstantCharacterUntyped;

{$APPTYPE CONSOLE}

{ A string constant's character given to an untyped const parameter (TO-DO-PAS "Native Pascal: E2010's Procedure for a
  Procedural Type, and a Constant String's Character Given to an Untyped Parameter, as dcc64"), as the VCL's
  M.WriteBuffer(Key[1], 4) gives one: the character's address in the constant's characters, those after it and the #0
  after the last read through it, by a constant index and by a variable's, of a constant made of others too, to a
  method's and a routine's parameter and through a typecast of it. The output is dcc64's. }

uses
  System.SysUtils, System.Classes;

const
  Key = 'abcd';
  Wide = #$0416#$4E2D'z';
  Joined = Key + 'ef';

procedure Show(const A; Count: Integer);
var
  P: PByte;
  I: Integer;
begin
  P := @A;
  for I := 0 to Count - 1 do
    Write(IntToHex(P[I], 2), ' ');
  WriteLn;
end;

function First(const A): Char;
begin
  Result := Char(A);
end;

var
  M: TMemoryStream;
  B: TBytes;
  I: Integer;
begin
  M := TMemoryStream.Create;
  try
    M.WriteBuffer(Key[1], 4);
    M.WriteBuffer(Key[3], SizeOf(Char));
    WriteLn(M.Size);
    SetLength(B, M.Size);
    M.Position := 0;
    M.ReadBuffer(B[0], M.Size);
    for I := 0 to High(B) do
      Write(IntToHex(B[I], 2), ' ');
    WriteLn;
  finally
    M.Free;
  end;
  Show(Key[2], 6);
  Show(Key[4], 4);
  I := 3;
  Show(Key[I], 2);
  WriteLn(First(Key[2]), First(Key[I]), First(Joined[5]));
  Show(Wide[2], 4);
  Show(Joined[6], 4);
end.

(* Output:
6
61 00 62 00 63 00 
62 00 63 00 64 00 
64 00 00 00 
63 00 
bce
2D 4E 7A 00 
66 00 00 00 
*)

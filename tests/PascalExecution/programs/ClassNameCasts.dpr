program ClassNameCasts;

{$APPTYPE CONSOLE}

// A class's name cast to an integer or a pointer type (NativeInt(TChild), Pointer(TChild), Integer(TBase), NativeUInt), as
// dcc64 37.0 takes it, the class's handle, the same as its class reference's and an object's ClassType's (TO-DO-PAS "Native
// Pascal: A Type's Name That Is No Class's as a Value", its probes). The output is dcc64's.

(* Output:
TRUE TRUE TRUE
TRUE
TRUE TRUE
*)

type
  TBase = class end;
  TChild = class(TBase) end;
var
  C: TClass; I: Integer; N: NativeInt; P: Pointer; O: TObject;
begin
  C := TChild;
  N := NativeInt(TChild);
  P := Pointer(TChild);
  WriteLn(N = NativeInt(C), ' ', P = Pointer(C), ' ', Pointer(TBase) <> Pointer(TChild));
  I := Integer(TBase);
  WriteLn(I = Integer(NativeInt(Pointer(TBase))));
  O := TChild.Create;
  WriteLn(Pointer(O.ClassType) = Pointer(TChild), ' ', NativeUInt(TChild) = NativeUInt(O.ClassType));
  O.Free;
end.

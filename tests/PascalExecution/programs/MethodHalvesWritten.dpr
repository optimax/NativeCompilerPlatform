program MethodHalvesWritten;
{ A field of a method pointer's TMethod typecast assigned (TO-DO-PAS "Native Pascal: A Field of a Method Pointer's TMethod
  Typecast Assigned"), as dcc64 37.0 writes it: TMethod(E).Data := B rebinds E to another object, TMethod(E).Code := P to
  another method's code or a routine's address (called with the object first), both read back; TMethod(F) := M writes all
  of F; a record's field, an object's field and an array's element written so; Code := nil makes E unassigned; Code then
  Data written into a nil E. (Data written while E's code is nil is not kept in npas: the Language Reference's section 16.) }

{$APPTYPE CONSOLE}

type
  TNotify = procedure(Sender: TObject) of object;

  TFoo = class
    N: Integer;
    FEv: TNotify;
    procedure Show(Sender: TObject);
    procedure Other(Sender: TObject);
  end;

  THolder = record
    Ev: TNotify;
  end;

procedure TFoo.Show(Sender: TObject); begin Writeln('Show ', N); end;
procedure TFoo.Other(Sender: TObject); begin Writeln('Other ', N); end;

procedure Plain(Self: TObject; Sender: TObject); begin Writeln('Plain ', TFoo(Self).N); end;

var
  E, F: TNotify;
  A, B: TFoo;
  M: TMethod;
  H: THolder;
  Arr: array[0..1] of TNotify;
  I: Integer;
begin
  A := TFoo.Create;
  A.N := 1;
  B := TFoo.Create;
  B.N := 2;
  E := A.Show;
  TMethod(E).Data := B;
  E(nil);
  TMethod(E).Code := @TFoo.Other;
  E(nil);
  TMethod(E).Code := @Plain;
  E(nil);
  Writeln(TMethod(E).Data = Pointer(B), ' ', TMethod(E).Code = @Plain);
  M.Code := @TFoo.Show;
  M.Data := A;
  TMethod(F) := M;
  F(nil);
  H.Ev := A.Show;
  TMethod(H.Ev).Data := B;
  H.Ev(nil);
  B.FEv := B.Show;
  TMethod(B.FEv).Data := A;
  B.FEv(nil);
  I := 1;
  Arr[I] := A.Other;
  TMethod(Arr[I]).Data := B;
  Arr[1](nil);
  TMethod(E).Code := nil;
  Writeln(Assigned(E));
  TMethod(E).Code := @TFoo.Show;
  TMethod(E).Data := B;
  E(nil);
  E := nil;
  TMethod(E).Code := @TFoo.Other;
  TMethod(E).Data := A;
  Writeln(Assigned(E));
  E(nil);
  A.Free;
  B.Free;
end.

(* Output:
Show 2
Other 2
Plain 2
TRUE TRUE
Show 1
Show 2
Show 1
Other 2
FALSE
Show 2
TRUE
Other 1
*)

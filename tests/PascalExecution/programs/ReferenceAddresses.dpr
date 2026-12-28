program ReferenceAddresses;
{ @X of a variable of a reference to type is the variable's address, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: @ of
  a Reference-to Variable as Its Address"): @R = @R2 false for two variables holding one anonymous method, @R = @R true,
  @R = nil false whether R holds one or not; the address kept in a Pointer and compared, Addr(R) the same; the reference
  read through the address (PPointer(@R)^, one for two variables holding one anonymous method, nil for none) and called
  through a typed pointer to it; an object's field, a record's field (at the record's address), an array's elements (the
  first at the array's), a const, var and value parameter (a const one a copy of its own, a var one the caller's
  variable); a reference to a function; and System.Messaging's Unsubscribe, which compares the references through the
  addresses. }
uses
  System.Messaging;

type
  TRef0 = reference to procedure;
  TRefF = reference to function(X: Integer): Integer;
  PRef0 = ^TRef0;
  THolder = class
    Listener: TRef0;
  end;
  TRec = record
    R: TRef0;
  end;

procedure Same(const A, B: TRef0);
begin
  WriteLn(@A = @B, ' ', PPointer(@A)^ = PPointer(@B)^);
end;

procedure ByVar(var A: TRef0; const B: TRef0);
begin
  WriteLn(@A = @B, ' ', PPointer(@A)^ = PPointer(@B)^);
end;

procedure ByValue(A: TRef0; var B: TRef0);
begin
  WriteLn(@A = @B, ' ', PPointer(@A)^ = PPointer(@B)^);
end;

var
  R, R2: TRef0;
  F: TRefF;
  Ptr: Pointer;
  PR: PRef0;
  H: THolder;
  Rec: TRec;
  Arr: array[0..1] of TRef0;
  Heard: Integer;
  Listener, Other: TMessageListener;

begin
  WriteLn(@R = nil, ' ', @R <> nil, ' ', Assigned(R), ' ', nil = @R);
  WriteLn(PPointer(@R)^ = nil);
  R := procedure begin WriteLn('called R') end;
  R2 := R;
  WriteLn(@R = @R2, ' ', @R = @R, ' ', @R <> @R2);
  WriteLn(PPointer(@R)^ = PPointer(@R2)^);
  R2 := procedure begin WriteLn('called R2') end;
  WriteLn(PPointer(@R)^ = PPointer(@R2)^);
  Ptr := @R;
  WriteLn(Ptr = @R, ' ', Ptr = @R2, ' ', @R = Ptr);
  PR := @R2;
  PR^();
  PR := Ptr;
  PR^();
  WriteLn(Addr(R) = @R, ' ', Addr(R) = Addr(R2));
  H := THolder.Create;
  H.Listener := R;
  WriteLn(@H.Listener = @R, ' ', PPointer(@H.Listener)^ = PPointer(@R)^);
  Rec.R := R;
  WriteLn(@Rec.R = @Rec, ' ', PPointer(@Rec.R)^ = PPointer(@R)^);
  Arr[0] := R;
  Arr[1] := R;
  WriteLn(@Arr[0] = @Arr[1], ' ', PPointer(@Arr[0])^ = PPointer(@Arr[1])^, ' ', @Arr[0] = @Arr);
  Same(R, R);
  ByVar(R, R);
  ByVar(R, R2);
  ByValue(R, R);
  F := function(X: Integer): Integer begin Result := X * 2 end;
  WriteLn(@F <> nil, ' ', PPointer(@F)^ <> nil);
  F := nil;
  WriteLn(@F <> nil, ' ', PPointer(@F)^ <> nil);
  H.Free;

  Heard := 0;
  Listener := procedure(const Sender: TObject; const M: TMessage) begin Inc(Heard) end;
  Other := Listener;
  TMessageManager.DefaultManager.SubscribeToMessage(TMessage, Listener);
  TMessageManager.DefaultManager.SendMessage(nil, TMessage.Create);
  WriteLn(Heard);
  TMessageManager.DefaultManager.Unsubscribe(TMessage, Other, True);
  TMessageManager.DefaultManager.SendMessage(nil, TMessage.Create);
  WriteLn(Heard);
end.

(* Output:
FALSE TRUE FALSE FALSE
TRUE
FALSE TRUE TRUE
TRUE
FALSE
TRUE FALSE TRUE
called R2
called R
TRUE FALSE
FALSE TRUE
TRUE TRUE
FALSE TRUE TRUE
FALSE TRUE
FALSE TRUE
FALSE FALSE
FALSE TRUE
TRUE TRUE
TRUE FALSE
1
1
*)

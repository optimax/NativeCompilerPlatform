program HeadingPointerTypes;

{ A pointer type written ^T in a routine's or a procedural type's heading, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: E2029 for a Generic Class's Method Result Written ^T"): E2029 "Identifier expected but '^' found" at the caret, in
  a result type and in a parameter's type, of a generic class's or record's method at its declaration and its
  implementation, of a class's method, of a routine and of a procedural type; the type is then read on from T, so that the
  implementation matches its declaration and Result is a T (an Integer's E2010 for nil). A field keeps ^T. }

{$APPTYPE CONSOLE}

type
  TGen<T> = class
    P: ^T;
    function Get: ^T;
    procedure Put(P: ^T);
  end;
  TPlain = class
    function Get: ^Integer;
    procedure Put(P: ^Integer);
  end;
  TRec<T> = record
    P: ^T;
    function Get: ^T;
  end;
  TP = procedure(P: ^Integer);
  TF = function: ^Integer;
  TR = reference to function(X: Integer): ^Integer;

function TGen<T>.Get: ^T;
begin
  Result := Default(T);
end;

procedure TGen<T>.Put(P: ^T);
begin
end;

function TPlain.Get: ^Integer;
begin
  Result := nil;
end;

procedure TPlain.Put(P: ^Integer);
begin
end;

function TRec<T>.Get: ^T;
begin
  Result := Default(T);
end;

function Top: ^Integer;
begin
  Result := nil;
end;

procedure TopPut(P: ^Integer);
begin
end;

procedure Two(const A: ^Integer; var B: ^Integer);
begin
end;

begin
end.

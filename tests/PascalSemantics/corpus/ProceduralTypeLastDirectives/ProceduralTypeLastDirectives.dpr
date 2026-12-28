program ProceduralTypeLastDirectives;
{ A procedural type's last directives as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Type Declaration's Stray
  Tokens and a Procedural Type's Last Directives, as dcc64"): a name followed by < among them E2070, the name after < the
  next declaration's, its = taken after > and its type read (Foo<T> = class end: T a class, Foo no type); a convention after
  library E1030, the convention the next declaration's, of skipped where its = is missing, object then its type, "'END'
  expected" at the semicolon. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TGeneric = procedure Foo<T> = class end;
  TClassUse = T;
  TNextLine = procedure
  TD<U> = class
    X: Integer;
  end;
  TRecordAfter = procedure Bar<V> = record X: Integer; end;
  TLibrary = procedure library cdecl of object;
  TLibraryFar = procedure library Baz          of object;
  TLibraryFields = procedure library stdcall of object X: Integer; end;
  TLast = Byte;

var
  C: TClassUse;
  U: U;
  L: TLast;
begin
  C := nil;
  L := 1;
  WriteLn(L, C = nil, SizeOf(U), SizeOf(V));
end.

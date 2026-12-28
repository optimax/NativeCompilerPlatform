program ProceduralTypeDirectives;
{ A procedural type's directives after its parameters, on dcc64 37.0's lines and with its codes (TO-DO-PAS "Native
  Pascal: A Procedural Type's Directives After Its Parameters, as dcc64", its probes). of after a reference type, and
  after a convention after a semicolon, is "';' expected but 'OF' found", the declaration ending there, of and the tokens
  after it skipped up to a name, a semicolon or a word that ends declarations, a name no '=' follows the next
  declaration's ("'=' expected" after it, left out within 10 columns). A hint after a procedural type (deprecated,
  platform, experimental, and inline, local, unsafe and noreturn) is E1030, its directives read on after it, and library
  so after another directive; library first is the declaration's hint, W1001 where the type is used. One convention
  after a semicolon is taken, not in a reference type, not varargs; a second one is the next declaration's name, "'='
  expected" (or "',' or ':' expected" among variables and fields) at the semicolon after it. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRef1 = reference to procedure of object;
  TRef2 = Byte;

  TRef3 = reference to procedure(X: Integer) cdecl of object;
  TRef4 = Byte;

  TRef5 = reference to procedure of object
    deprecated;
  TRef6 = Byte;

  TRef7 = reference to procedure of object; stdcall;
  TRef8 = Byte;

  TRef9 = reference to procedure of TObject;
  TRef10 = Byte;

  TRef11 = reference to function: Integer of object
  TRef12 = Byte;

  TRef13 = reference to procedure of object = Byte;
  TRef14 = Byte;

  TRef15 = reference to procedure stdcall of object deprecated;
  TRef16 = Byte;

  THint1 = procedure(X: Integer) of object deprecated;

  THint2 = procedure(X: Integer) cdecl deprecated;

  THint3 = procedure(X: Integer) cdecl of object deprecated;

  THint4 = procedure platform;

  THint5 = procedure experimental;

  THint6 = function: Integer deprecated 'use another';

  THint7 = reference to procedure deprecated;

  THint8 = procedure
    deprecated;

  THint9 = procedure deprecated platform;

  THint10 = procedure deprecated stdcall;

  THint11 = procedure deprecated; stdcall;

  THint12 = procedure of object platform; cdecl;

  THint13 = procedure; stdcall deprecated;

  THint14 = procedure deprecated library;

  THint15 = procedure stdcall library;

  THint16 = procedure deprecated of object;

  THint17 = procedure of object; cdecl deprecated;

  THint18 = procedure of object deprecated library;

  THint19 = procedure inline;

  THint20 = procedure local;

  THint21 = procedure unsafe;

  THint22 = procedure noreturn;

  TLib1 = procedure library;

  TLib2 = procedure library deprecated 'old';

  TLib3 = reference to procedure library;

  TLib4 = procedure of object library;

  TLib5 = procedure stdcall deprecated of object library;

  TSemi1 = procedure(X: Integer) of object; cdecl; stdcall;
  TSemi2 = Byte;

  TSemi3 = procedure(X: Integer); cdecl; stdcall;
  TSemi4 = Byte;

  TSemi5 = procedure; cdecl; stdcall; pascal;
  TSemi6 = Byte;

  TSemi7 = procedure; cdecl;
    stdcall;
    pascal;
  TSemi8 = Byte;

  TSemi9 = procedure(X: Integer) cdecl of object; stdcall; pascal;
  TSemi10 = Byte;

  TSemi11 = procedure; cdecl of object;
  TSemi12 = Byte;

  TSemi13 = procedure stdcall; cdecl of object; stdcall;
  TSemi14 = Byte;

  TSemi15 = procedure; cdecl of object
    deprecated;
  TSemi16 = Byte;

  TSemi17 = procedure of object
    ; cdecl
    ; stdcall;
  TSemi18 = Byte;

  TSemi19 = reference to procedure;
    stdcall;
  TSemi20 = Byte;

  TSemi21 = reference to function: Integer stdcall;
    cdecl;
  TSemi22 = Byte;

  TSemi23 = procedure;
    varargs;
  TSemi24 = Byte;

  TSemi25 = function(F: PAnsiChar): Integer cdecl;
    varargs;
  TSemi26 = Byte;

  TTaken1 = procedure stdcall; cdecl;
  TTaken2 = procedure cdecl stdcall;
  TTaken3 = procedure; cdecl stdcall;
  TTaken4 = function: Integer stdcall; cdecl;
  TTaken5 = procedure varargs; cdecl;
  TTaken6 = function(F: PAnsiChar): Integer; cdecl varargs;
  TTaken7 = procedure; cdecl; Register = Byte;

var
  V1: procedure deprecated;
  V2: procedure of object platform;
  V3: procedure cdecl experimental;
  V4: procedure; cdecl;
    winapi;
  V5: Integer;
  L1: TLib1;
  L2: TLib2;
  L3: TLib3;
  L4: TLib4;
  L5: TLib5;
  H1: THint1;

type
  TFields = record
    F1: procedure deprecated;
    F2: procedure; cdecl;
      stdcall;
    F3: Integer;
  end;

begin
end.

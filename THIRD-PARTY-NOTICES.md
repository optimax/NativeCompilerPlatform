# Third-Party Software Notices

Native Compiler Platform (DevTools)\
Optimax Technologies Inc.

The Native Compiler Platform and its tools use the third-party software listed below. Each component is licensed by its authors under the license reproduced in this file. Those licenses cover only the components named; they do not change the license of the Native Compiler Platform.

## Roslyn (Microsoft.CodeAnalysis.CSharp 5.9.0)

Used by the platform's C# frontend and its tools as a NuGet package, and its parser and binder, extracted as source, compiled natively into the test harnesses `tests\ParserNative` and `tests\BinderNative` build and into the native `ncs` that `tests\SelfHost` builds; the layout of the native `ncs` (`tests\SelfHost\layout.sh`) redistributes it in that binary form. Source: https://github.com/dotnet/roslyn, commit `35d9211b841e7613c1d2f8f5af6d628ace696c4c`, `License.txt`.

```text
The MIT License (MIT)

Copyright (c) .NET Foundation and Contributors

All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## .NET Runtime (dotnet/runtime v10.0.9)

The source of System.Reflection.Metadata, with the files of `src/libraries/Common/src` its project links, is compiled into the native Roslyn binder and into the native `ncs` that `tests\SelfHost\layout.sh` lays out; the native core's `System.Text.RegularExpressions` (`runtime\NativeCore\System\Text\RegularExpressions`) is a port of dotnet/runtime's source, compiled with every program; and the native core reproduces .NET's exception messages word for word and some of its algorithms exactly (`Version.GetHashCode`, `Tuple.CombineHashCodes`, the custom numeric formats of `Number.NumberToStringFormat` and others), and its `PriorityQueue<TElement, TPriority>`, `LinkedList<T>`, `SortedList<TKey, TValue>`, `SortedSet<T>` and `Collection<T>` are ported from System.Collections' and System.Private.CoreLib's code (`runtime\NativeCore\System\Collections`); the generic math interfaces' transcendental members of `double` and `float` that .NET computes itself (`runtime\NativeCore\NativeCore\GenericMathTranscendental.cs`) are dotnet/runtime's `Double.cs` and `Single.cs` code, some of it based on AMD's aocl-libm-ose (its notice below). Source: https://github.com/dotnet/runtime, tag `v10.0.9`, commit `5eaa18a9f3398d54ba9b8c0974d88171663be892` (`upstream\runtime`), `LICENSE.TXT`.

```text
The MIT License (MIT)

Copyright (c) .NET Foundation and Contributors

All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Printing Floating-Point Numbers (Dragon4)

The native core formats doubles and floats with Dragon4 (`runtime\NativeCore\NativeCore\FloatingFormat.cs`) as .NET's `Number.Dragon4` does, which ports Ryan Juckett's implementation; altered: in C# for the native core. The notice as dotnet/runtime's `THIRD-PARTY-NOTICES.TXT` (v10.0.9) gives it.

```text
/******************************************************************************
  Copyright (c) 2014 Ryan Juckett
  http://www.ryanjuckett.com/

  This software is provided 'as-is', without any express or implied
  warranty. In no event will the authors be held liable for any damages
  arising from the use of this software.

  Permission is granted to anyone to use this software for any purpose,
  including commercial applications, and to alter it and redistribute it
  freely, subject to the following restrictions:

  1. The origin of this software must not be misrepresented; you must not
     claim that you wrote the original software. If you use this software
     in a product, an acknowledgment in the product documentation would be
     appreciated but is not required.

  2. Altered source versions must be plainly marked as such, and must not be
     misrepresented as being the original software.

  3. This notice may not be removed or altered from any source
     distribution.
******************************************************************************/
```

## Unicode Character Database

The native core's Unicode tables (`runtime\NativeCore\NativeCore\UnicodeData.cs`, which `tools\UnicodeData` generates from the .NET runtime's data), their copy in Native Pascal's run-time library (`src\frontends\pascal\NativePascal.Helpers\Units\System.Character.pas`, which `tests\PascalSemantics --update` copies from the core's) and the native core's regular expressions' case-equivalence table (`RegexCaseEquivalences.Data.cs`, generated by dotnet/runtime from Unicode's data) are made from the Unicode Character Database. The notice as dotnet/runtime's `THIRD-PARTY-NOTICES.TXT` (v10.0.9) gives it.

```text
https://www.unicode.org/license.html

Copyright © 1991-2024 Unicode, Inc. All rights reserved.
Distributed under the Terms of Use in https://www.unicode.org/copyright.html.

Permission is hereby granted, free of charge, to any person obtaining a
copy of data files and any associated documentation (the "Data Files") or
software and any associated documentation (the "Software") to deal in the
Data Files or Software without restriction, including without limitation
the rights to use, copy, modify, merge, publish, distribute, and/or sell
copies of the Data Files or Software, and to permit persons to whom the
Data Files or Software are furnished to do so, provided that either (a)
this copyright and permission notice appear with all copies of the Data
Files or Software, or (b) this copyright and permission notice appear in
associated Documentation.

THE DATA FILES AND SOFTWARE ARE PROVIDED "AS IS", WITHOUT WARRANTY OF ANY
KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT OF
THIRD PARTY RIGHTS.

IN NO EVENT SHALL THE COPYRIGHT HOLDER OR HOLDERS INCLUDED IN THIS NOTICE
BE LIABLE FOR ANY CLAIM, OR ANY SPECIAL INDIRECT OR CONSEQUENTIAL DAMAGES,
OR ANY DAMAGES WHATSOEVER RESULTING FROM LOSS OF USE, DATA OR PROFITS,
WHETHER IN AN ACTION OF CONTRACT, NEGLIGENCE OR OTHER TORTIOUS ACTION,
ARISING OUT OF OR IN CONNECTION WITH THE USE OR PERFORMANCE OF THE DATA
FILES OR SOFTWARE.

Except as contained in this notice, the name of a copyright holder shall
not be used in advertising or otherwise to promote the sale, use or other
dealings in these Data Files or Software without prior written
authorization of the copyright holder.
```

## puff.c (zlib's contrib/puff)

The native core's inflater (`NativeCore.Inflater` in `runtime\NativeCore\System\IO\Compression.cs`) is a translation of Mark Adler's puff.c, version 2.3 (Copyright (C) 2002-2013 Mark Adler), into C#, altered: it inflates into a growing array, gives what it inflated where the input ends early, and throws .NET's error for data that is not deflate. Source: https://github.com/madler/zlib, tag `v1.3.1`, `contrib/puff/puff.c` and `puff.h`. The notice as `puff.h` gives it.

```text
Copyright (C) 2002-2013 Mark Adler, all rights reserved
version 2.3, 21 Jan 2013

This software is provided 'as-is', without any express or implied
warranty.  In no event will the author be held liable for any damages
arising from the use of this software.

Permission is granted to anyone to use this software for any purpose,
including commercial applications, and to alter it and redistribute it
freely, subject to the following restrictions:

1. The origin of this software must not be misrepresented; you must not
   claim that you wrote the original software. If you use this software
   in a product, an acknowledgment in the product documentation would be
   appreciated but is not required.
2. Altered source versions must be plainly marked as such, and must not be
   misrepresented as being the original software.
3. This notice may not be removed or altered from any source distribution.

Mark Adler    madler@alumni.caltech.edu
```

## CORE-MATH

The correctly rounded math library's functions (`runtime\CoreMath`, built into `CoreMath.nlib`, which a layout has beside the compilers), on which the native core's transcendental functions of `Math` and `MathF` and Native Pascal's of `System` and `System.Math` are built, are translations of CORE-MATH's correctly rounded functions into C#, each file carrying its source file's copyright and notice; altered: in C#, rounding to nearest only, without the floating-point environment's flags, with the processor's fused multiply-add computed in software. Source: https://gitlab.inria.fr/core-math/core-math, commit `f36105912bb1608ac66473724071ad31d1b5548f` (`upstream\core-math`), `LICENSE`.

```text
The CORE-MATH code is distributed under the following license
(MIT license, https://spdx.org/licenses/MIT).

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## AMD aocl-libm-ose

The generic math members `SinPi`, `CosPi`, `TanPi`, `SinCosPi` and `Hypot` of `double` and `float` (`runtime\NativeCore\NativeCore\GenericMathTranscendental.cs`) are dotnet/runtime's code, which is based on AMD's aocl-libm-ose (`sinpi`, `cospi`, `tanpi`, `hypot` and their `float` forms). The notice as dotnet/runtime's `THIRD-PARTY-NOTICES.TXT` (v10.0.9) gives it.

```text
Copyright (C) 2008-2020 Advanced Micro Devices, Inc. All rights reserved.

Redistribution and use in source and binary forms, with or without modification,
are permitted provided that the following conditions are met:
1. Redistributions of source code must retain the above copyright notice,
   this list of conditions and the following disclaimer.
2. Redistributions in binary form must reproduce the above copyright notice,
   this list of conditions and the following disclaimer in the documentation
   and/or other materials provided with the distribution.
3. Neither the name of the copyright holder nor the names of its contributors
   may be used to endorse or promote products derived from this software without
   specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND
ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED
WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED.
IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT,
INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING,
BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA,
OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY,
WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE
POSSIBILITY OF SUCH DAMAGE.
```

## Microsoft's Windows Metadata (Microsoft.Windows.SDK.Win32Metadata 71.0.45-preview)

The run-time library's Windows units `Winapi.Windows`, `Winapi.Messages`, `Winapi.CommCtrl`, `Winapi.CommDlg`, `Winapi.Dlgs`, `Winapi.RichEdit`, `Winapi.FlatSB`, `Winapi.UxTheme`, `Winapi.DwmApi`, `Winapi.MultiMon`, `Winapi.ShellAPI`, `Winapi.ShlObj`, `Winapi.ShellScaling`, `Winapi.Imm`, `Winapi.MsCTF`, `Winapi.UIAutomation`, `Winapi.PenInputPanel`, `Winapi.TpcShrd`, `Winapi.Wincodec`, `Winapi.WinSpool` and `Winapi.WTSApi32` (`src\frontends\pascal\NativePascal.Helpers\Units`) are generated by `tools\WinapiGenerator` from Microsoft's Windows metadata, the `Windows.Win32.winmd` of the NuGet package `Microsoft.Windows.SDK.Win32Metadata`, version 71.0.45-preview (© Microsoft Corporation): the declarations of Windows' API they hold (the routines, their parameters, the constants and the structures' layouts) are taken from the metadata, under Delphi's names; what the metadata lacks is written for Native Pascal. The metadata itself is not in this repository and is not distributed: it is the generator's input only, fetched on demand, and the generated units hold everything the builds need. The generated units are committed and ship with Native Pascal's run-time library, under this notice: the goals' clean provenance allows declarations generated from Microsoft's Windows metadata, while no proprietary source code is copied (the user, 2026-11-15, answer (a) to TO-DO "Provenance: The Windows Metadata Units and "No Proprietary Source""; `Documents\DevTools-Project-Goals.md`). Source: https://www.nuget.org/packages/Microsoft.Windows.SDK.Win32Metadata/71.0.45-preview (project https://github.com/microsoft/win32metadata). The package's license is the file its `.nuspec` names, `sdk_license.txt`, the license terms of the Windows SDK, not the MIT license of the repository `microsoft/win32metadata`:

```text
MICROSOFT SOFTWARE LICENSE TERMS
MICROSOFT WINDOWS SOFTWARE DEVELOPMENT KIT (SDK) FOR WINDOWS 10 
_______________________________________________________________________________________________________
These license terms are an agreement between Microsoft Corporation (or based on where you live, one of its affiliates) and you. Please read them. They apply to the software named above, which includes the media on which you received it, if any. The terms also apply to any Microsoft
  • APIs (i.e., APIs included with the installation of the SDK or APIs accessed by installing extension packages or service to use with the SDK),
  • updates,
  • supplements,
  • internet-based services, and
  • support services
for this software, unless other terms accompany those items. If so, those terms apply.
By using the software, you accept these terms. If you do not accept them, do not use the software. 
As described below, using some features also operates as your consent to the transmission of certain standard computer information for Internet-based services.
________________________________________________________________________________________________ 
If you comply with these license terms, you have the rights below.
  1. INSTALLATION AND USE RIGHTS.  
    a. You may install and use any number of copies of the software on your devices to design, develop and test your programs that run on a Microsoft operating system. Further, you may install, use and/or deploy via a network management system or as part of a desktop image, any number of copies of the software on computer devices within your internal corporate network to design, develop and test your programs that run on a Microsoft operating system. Each copy must be complete, including all copyright and trademark notices. You must require end users to agree to terms that protect the software as much as these license terms. 
    b. Utilities.  The software contains certain components that are identified in the Utilities List located at http://go.microsoft.com/fwlink/?LinkId=524839.  Depending on the specific edition of the software, the number of Utility files you receive with the software may not be equal to the number of Utilities listed in the Utilities List.   Except as otherwise provided on the Utilities List for specific files, you may copy and install the Utilities you receive with the software on to other third party machines. These Utilities may only be used to debug and deploy your programs and databases you have developed with the software.  You must delete all the Utilities installed onto a third party machine within the earlier of (i) when you have finished debugging or deploying your programs; or (ii) thirty (30) days after installation of the Utilities onto that machine. We may add additional files to this list from time to time.
    c. Build Services and Enterprise Build Servers.  You may install and use any number of copies of the software onto your build machines or servers, solely for the purpose of:
      i. Compiling, building, verifying and archiving your programs;
      ii. Creating and configuring build systems internal to your organization to support your internal build environment; or
      iii. Enabling a service for third parties to design, develop and test programs or services that run on a Microsoft operating system. 
    d. Included Microsoft Programs. The software contains other Microsoft programs. The license terms with those programs apply to your use of them.
    e. Third Party Notices.  The software may include third party code that Microsoft, not the third party, licenses to you under this agreement. Notices, if any, for the third party code are included for your information only.  Notices, if any, for this third party code are included with the software and may be located at http://aka.ms/thirdpartynotices.
  2. ADDITIONAL LICENSING REQUIREMENTS AND/OR USE RIGHTS.
    a. Distributable Code. The software contains code that you are permitted to distribute in programs you develop if you comply with the terms below.
      i. Right to Use and Distribute. The code and test files listed below are “Distributable Code”.
        • REDIST.TXT Files. You may copy and distribute the object code form of code listed in REDIST.TXT files plus the files listed on the REDIST.TXT list located at http://go.microsoft.com/fwlink/?LinkId=524842. Depending on the specific edition of the software, the number of REDIST files you receive with the software may not be equal to the number of REDIST files listed in the REDIST.TXT List. We may add additional files to the list from time to time.
        • Third Party Distribution. You may permit distributors of your programs to copy and distribute the Distributable Code as part of those programs. 
      ii. Distribution Requirements. For any Distributable Code you distribute, you must
        • Add significant primary functionality to it in your programs;
        • For any Distributable Code having a filename extension of .lib, distribute only the results of running such Distributable Code through a linker with your program;
        • Distribute Distributable Code included in a setup program only as part of that setup program without modification;
        • Require distributors and external end users to agree to terms that protect it at least as much as this agreement;
        • For Distributable Code from the Windows Performance Toolkit portions of the software, distribute the unmodified software package as a whole with your programs, with the exception of the KernelTraceControl.dll and the WindowsPerformanceRecorderControl.dll which can be distributed with your programs;
        • Display your valid copyright notice on your programs; and
        • Indemnify, defend, and hold harmless Microsoft from any claims, including attorneys’ fees, related to the distribution or use of your programs. 
      iii. Distribution Restrictions. You may not
        • Alter any copyright, trademark or patent notice in the Distributable Code;
        • Use Microsoft’s trademarks in your programs’ names or in a way that suggests your programs come from or are endorsed by Microsoft;
        • Distribute partial copies of the Windows Performance Toolkit portion of the software package with the exception of the KernelTraceControl.dll and the WindowsPerformanceRecorderControl.dll which can be distributed with your programs;
        • Distribute Distributable Code to run on a platform other than the Microsoft operating system platform;
        • Include Distributable Code in malicious, deceptive or unlawful programs; or
        • Modified or distribute the source code of any Distributable Code so that any part of it becomes subject to an Excluded License. And Excluded License is on that requir3es, as a condition of use, modification or distribution, that
          • The code be disclosed or distributed in source code form; or
          • Others have the right to modify it.
    b. Additional Rights and Restrictions for Features made Available with the Software. 
      i. Windows App Requirements. If you intend to make your program available in the Windows Store, the program must comply with the Certification Requirements as defined and described in the App Developer Agreement, currently available at: https://msdn.microsoft.com/en-us/library/windows/apps/hh694058.aspx. 
      ii. Bing Maps. The software may include features that retrieve content such as maps, images and other data through the Bing Maps (or successor branded) application programming interface (the “Bing Maps API”) to create reports displaying data on top of maps, aerial and hybrid imagery. If these features are included, you may use these features to create and view dynamic or static documents only in conjunction with and through methods and means of access integrated in the software. You may not otherwise copy, store, archive, or create a database of the entity information including business names, addresses and geocodes available through the Bing Maps API. You may not use the Bing Maps API to provide sensor based guidance/routing, nor use any Road Traffic Data or Bird’s Eye Imager (or associated metadata) even if available through the Bing Maps API for any purpose. Your use of the Bing Maps API and associated content is also subject to the additional terms and conditions at http://go.microsoft.com/fwlink/?LinkId=21969.
      iii. Additional Mapping APIs. The software may include application programming interfaces that provide maps and other related mapping features and services that are not provided by Bing (the “Additional Mapping APIs”). These Additional Mapping APIs are subject to additional terms and conditions and may require payment of fees to Microsoft and/or third party providers based on the use or volume of use of such Additional Mapping APIs. These terms and conditions will be provided when you obtain any necessary license keys to use such Additional Mapping APIs or when you review or receive documentation related to the use of such Additional Mapping APIs.
      iv. Push Notifications. The Microsoft Push Notification Service may not be used to send notifications that are mission critical or otherwise could affect matters of life or death, including without limitation critical notifications related to a medical device or condition. MICROSOFT EXPRESSLY DISCLAIMS ANY WARRANTIES THAT THE USE OF THE MICROSOFT PUSH NOTIFICATION SERVICE OR DELIVERY OF MICROSOFT PUSH NOTIFICATION SERVICE NOTIFICATIONS WILL BE UNINTERRUPTED, ERROR FREE, OR OTHERWISE GUARANTEED TO OCCUR ON A REAL-TIME BASIS.
      v. Speech namespace API. Using speech recognition functionality via the Speech namespace APIs in a program requires the support of a speech recognition service. The service may require network connectivity at the time of recognition (e.g., when using a predefined grammar). In addition, the service may also collect speech-related data in order to provide and improve the service. The speech-related data may include, for example, information related to grammar size and string phrases in a grammar.
         Also, in order for a user to use speech recognition on the phone they must first accept certain terms of use. The terms of use notify the user that data related to their use of the speech recognition service will be collected and used to provide and improve the service. If a user does not accept the terms of use and speech recognition is attempted by the application, the operation will not work and an error will be returned to the application. 
      vi. PlayReady Support. The software may include the Windows Emulator, which contains Microsoft’s PlayReady content access technology.  Content owners use Microsoft PlayReady content access technology to protect their intellectual property, including copyrighted content.  This software uses PlayReady technology to access PlayReady-protected content and/or WMDRM-protected content.  Microsoft may decide to revoke the software’s ability to consume PlayReady-protected content for reasons including but not limited to (i) if a breach or potential breach of PlayReady technology occurs, (ii) proactive robustness enhancement, and (iii) if Content owners require the revocation because the software fails to properly enforce restrictions on content usage.  Revocation should not affect unprotected content or content protected by other content access technologies.  Content owners may require you to upgrade PlayReady to access their content.  If you decline an upgrade, you will not be able to access content that requires the upgrade and may not be able to install other operating system updates or upgrades.  
      vii. Package Managers. The software may include package managers, like NuGet, that give you the option to download other Microsoft and third party software packages to use with your application. Those packages are under their own licenses, and not this agreement. Microsoft does not distribute, license or provide any warranties for any of the third party packages.
      viii. Font Components. While the software is running, you may use its fonts to display and print content. You may only embed fonts in content as permitted by the embedding restrictions in the fonts; and temporarily download them to a printer or other output device to help print content. 
      ix. Notice about the H.264/AVD Visual Standard, and the VC-1 Video Standard. This software may include H.264/MPEG-4 AVC and/or VD-1 decoding technology. MPEG LA, L.L.C. requires this notice: 
        THIS PRODUCT IS LICENSED UNDER THE AVC AND THE VC-1 PATENT PORTFOLIO LICENSES FOR THE PERSONAL AND NON-COMMERCIAL USE OF A CONSUMER TO (i) ENCODE VIDEO IN COMPLIANCE WITH THE ABOVE STANDARDS (“VIDEO STANDARDS”) AND/OR (ii) DECODE AVC, AND VC-1 VIDEO THAT WAS ENCODED BY A CONSUMER ENGAGED IN A PERSONAL AND NON-COMMERCIAL ACTIVITY AND/OR WAS OBTAINED FROM A VIDEO PROVIDER LICENSED TO PROVIDE SUCH VIDEO. NONE OF THE LICENSES EXTEND TO ANY OTHER PRODUCT REGARDLESS OF WHETHER SUCH PRODUCT IS INCLUDED WITH THIS SOFTWARE IN A SINGLE ARTICLE. NO LICENSE IS GRANTED OR SHALL BE IMPLIED FOR ANY OTHER USE. ADDITIONAL INFORMATION MAY BE OBTAINED FROM MPEG LA, L.L.C. SEE WWW.MPEGLA.COM.
        For clarification purposes, this notice does not limit or inhibit the use of the software for normal business uses that are personal to that business which do not include (i) redistribution of the software to third parties, or (ii) creation of content with the VIDEO STANDARDS compliant technologies for distribution to third parties.
  3. INTERNET-BASED SERVICES. Microsoft provides Internet-based services with the software. It may change or cancel them at any time. 
    a. Consent for Internet-Based Services. The software features described below and in the privacy statement at http://go.microsoft.com/fwlink/?LinkId=521839 connect to Microsoft or service provider computer systems over the Internet. In some cases, you will not receive a separate notice when they connect. In some cases, you may switch off these features or not use them as described in the applicable product documentation. By using these features, you consent to the transmission of this information. Microsoft does not use the information to identify or contact you.
      i. Computer Information. The following features use Internet protocols, which send to the appropriate systems computer information, such as your Internet protocol address, the type of operating system, browser, and name and version of the software you are using, and the language code of the device where you installed the software. Microsoft uses this information to make the Internet-based services available to you.
        • Software Use and Performance.  This software collects info about your hardware and how you use the software and automatically sends error reports to Microsoft.  These reports include information about problems that occur in the software.  Reports might unintentionally contain personal information. For example, a report that contains a snapshot of computer memory might include your name. Part of a document you were working on could be included as well, but this information in reports or any info collected about hardware or your software use will not be used to identify or contact you.
        • Digital Certificates. The software uses digital certificates. These digital certificates confirm the identity of Internet users sending X.509 standard encryption information. They also can be used to digitally sign files and macros to verify the integrity and origin of the file contents. The software retrieves certificates and updates certificate revocation lists using the Internet, when available.
        • Windows Application Certification Kit. To ensure you have the latest certification tests, when launched this software periodically checks a Windows Application Certification Kit file on download.microsft.com to see if an update is available.  If an update is found, you are prompted and provided a link to a web site where you can download the update. You may use the Windows Application Certification Kit solely to test your programs before you submit them for a potential Microsoft Windows Certification and for inclusion on the Microsoft Windows Store. The results you receive are for informational purposes only. Microsoft has no obligation to either (i) provide you with a Windows Certification for your programs and/or ii) include your program in the Microsoft Windows Store.  
        • Microsoft Digital Rights Management for Silverlight. 
          If you use Silverlight to access content that has been protected with Microsoft Digital Rights Management (DRM), in order to let you play the content, the software may automatically
            • request media usage rights from a rights server on the Internet and
            • download and install available DRM Updates.
          For more information about this feature, including instructions for turning the Automatic Updates off, go to http://go.microsoft.com/fwlink/?LinkId=147032.
        • Web Content Features.  Features in the software can retrieve related content from Microsoft and provide it to you. To provide the content, these features send to Microsoft the type of operating system, name and version of the software you are using, type of browser and language code of the device where you installed the software. Examples of these features are clip art, templates, online training, online assistance, help and Appshelp. You may choose not to use these web content features.
      ii. Use of Information. We may use  nformation collected about software use and performance to provide and improve Microsoft software and services as further described in Microsoft’s Privacy Statement available at: https://go.microsoft.com/fwlink/?LinkID=521839. We may also share it with others, such as hardware and software vendors. They may use the information to improve how their products run with Microsoft software.
      iii. Misuse of Internet-based Services. You may not use these services in any way that could harm them or impair anyone else’s use of them. You may not use the services to try to gain unauthorized access to any service, data, account or network by any means. 
  4. YOUR COMPLIANCE WITH PRIVACY AND DATA PROTECTION LAWS.
    a. Personal Information Definition. "Personal Information" means any information relating to an identified or identifiable natural person; an identifiable natural person is one who can be identified, directly or indirectly, in particular by reference to an identifier such as a name, an identification number, location data, an online identifier or to one or more factors specific to the physical, physiological, genetic, mental, economic, cultural or social identity of that natural person.
    b. Collecting Personal Information using Packaged and Add-on APIs.  If you use any API to collect personal information from the software, you must comply with all laws and regulations applicable to your use of the data accessed through APIs including without limitation laws related to privacy, biometric data, data protection, and confidentiality of communications. Your use of the software is conditioned upon implementing and maintaining appropriate protections and measures for your applications and services, and that includes your responsibility to the data obtained through the use of APIs. For the data you obtained through any APIs, you must: 
      i. obtain all necessary consents before collecting and using data and only use the data for the limited purposes to which the user consented, including any consent to changes in use; 
      ii. In the event you’re storing data, ensure that data is kept up to date and implement corrections, restrictions to data, or the deletion of data as updated through packaged or add-on APIs or upon user request if required by applicable law;
      iii. implement proper retention and deletion policies, including deleting all data when as directed by your users or as required by applicable law; and
      iv. maintain and comply with a written statement available to your customers that describes your privacy practices regarding data and information you collect, use and that you share with any third parties. 
    c. Location Framework. The software may contain a location framework component or APIs that enable support of location services in programs.  Programs that receive device location must comply with the requirements related to the Location Service APIs as described in the Microsoft Store Policies (https://docs.microsoft.com/en-us/legal/windows/agreements/store-policies).   If you choose to collect device location data outside of the control of Windows system settings, you must obtain legally sufficient consent for your data practices, and such practices must comply with all other applicable laws and regulations. 
    d. Security.  If your application or service collects, stores or transmits personal information, it must do so securely, by using modern cryptography methods.
  5. BACKUP COPY. You may make one backup copy of the software. You may use it only to reinstall the software.
  6. DOCUMENTATION. Any person that has valid access to your computer or internal network may copy and use the documentation for your internal, reference purposes.
  7. SCOPE OF LICENSE. The software is licensed, not sold. This agreement only gives you some rights to use the software. Microsoft reserves all other rights. Unless applicable law gives you more rights despite this limitation, you may use the software only as expressly permitted in this agreement. In doing so, you must comply with any technical limitations in the software that only allow you to use it in certain ways. You may not
    • Except for the Microsoft .NET Framework, you must obtain Microsoft's prior written approval to disclose to a third party the results of any benchmark test of the software.
    • work around any technical limitations in the software;
    • reverse engineer, decompile or disassemble the software, except and only to the extent that applicable law expressly permits, despite this limitation;
    • make more copies of the software than specified in this agreement or allowed by applicable law, despite this limitation;
    • publish the software for others to copy;
    • rent, lease or lend the software;
    • transfer the software or this agreement to any third party; or
    • use the software for commercial software hosting services.
  8. EXPORT RESTRICTIONS. The software is subject to United States export laws and regulations. You must comply with all domestic and international export laws and regulations that apply to the software. These laws include restrictions on destinations, end users and end use. For additional information, see www.microsoft.com/exporting.
  9. SUPPORT SERVICES. Because this software is “as is,” we may not provide support services for it.
  10. ENTIRE AGREEMENT. This agreement, and the terms for supplements, updates, Internet-based services and support services that you use, are the entire agreement for the software and support services.
  11. INDEPENDENT PARTIES.  Microsoft and you are independent contractors. Nothing in this agreement shall be construed as creating an employer-employee relationship, processor-subprocessor relationship, a partnership, or a joint venture between the parties.
  12. APPLICABLE LAW AND PLACE TO RESOLVE DISPUTES. If you acquired the software in the United States or Canada, the laws of the state or province where you live (or, if a business, where your principal place of business is located) govern the interpretation of this agreement, claims for its breach, and all other claims (including consumer protection, unfair competition, and tort claims), regardless of conflict of laws principles. If you acquired the software in any other country, its laws apply. If U.S. federal jurisdiction exists, you and Microsoft consent to exclusive jurisdiction and venue in the federal court in King County, Washington for all disputes heard in court. If not, you and Microsoft consent to exclusive jurisdiction and venue in the Superior Court of King County, Washington for all disputes heard in court.
  13. LEGAL EFFECT. This agreement describes certain legal rights. You may have other rights under the laws of your country. You may also have rights with respect to the party from whom you acquired the software. This agreement does not change your rights under the laws of your country if the laws of your country do not permit it to do so. 
  14. DISCLAIMER OF WARRANTY. The software is licensed “as-is.” You bear the risk of using it. Microsoft gives no express warranties, guarantees or conditions. You may have additional consumer rights or statutory guarantees under your local laws which this agreement cannot change. To the extent permitted under your local laws, Microsoft excludes the implied warranties of merchantability, fitness for a particular purpose and non-infringement.
  FOR AUSTRALIA – You have statutory guarantees under the Australian Consumer Law and nothing in these terms is intended to affect those rights.
  15. LIMITATION ON AND EXCLUSION OF REMEDIES AND DAMAGES. You can recover from Microsoft and its suppliers only direct damages up to U.S. $5.00. You cannot recover any other damages, including consequential, lost profits, special, indirect or incidental damages.
  This limitation applies to
    • anything related to the software, services, content (including code) on third party Internet sites, or third party programs; and
    • claims for breach of contract, breach of warranty, guarantee or condition, strict liability, negligence, or other tort to the extent permitted by applicable law.

  It also applies even if Microsoft knew or should have known about the possibility of the damages. The above limitation or exclusion may not apply to you because your country may not allow the exclusion or limitation of incidental, consequential or other damages.

Please note: As this software is distributed in Quebec, Canada, some of the clauses in this agreement are provided below in French.
Remarque : Ce logiciel étant distribué au Québec, Canada, certaines des clauses dans ce contrat sont fournies ci-dessous en français.
EXONÉRATION DE GARANTIE. Le logiciel visé par une licence est offert « tel quel ». Toute utilisation de ce logiciel est à votre seule risque et péril. Microsoft n’accorde aucune autre garantie expresse. Vous pouvez bénéficier de droits additionnels en vertu du droit local sur la protection des consommateurs, que ce contrat ne peut modifier. La ou elles sont permises par le droit locale, les garanties implicites de qualité marchande, d’adéquation à un usage particulier et d’absence de contrefaçon sont exclues.
LIMITATION DES DOMMAGES-INTÉRÊTS ET EXCLUSION DE RESPONSABILITÉ POUR LES DOMMAGES. Vous pouvez obtenir de Microsoft et de ses fournisseurs une indemnisation en cas de dommages directs uniquement à hauteur de 5,00 $ US. Vous ne pouvez prétendre à aucune indemnisation pour les autres dommages, y compris les dommages spéciaux, indirects ou accessoires et pertes de bénéfices.
Crete limitation concern:
• tout ce qui est relié au logiciel, aux services ou au contenu (y compris le code) figurant sur des sites Internet tiers ou dans des programmes tiers ; et
• les réclamations au titre de violation de contrat ou de garantie, ou au titre de responsabilité stricte, de négligence ou d’une autre faute dans la limite autorisée par la loi en vigueur.
Elle s’applique également, même si Microsoft connaissait ou devrait connaître l’éventualité d’un tel dommage. Si votre pays n’autorise pas l’exclusion ou la limitation de responsabilité pour les dommages indirects, accessoires ou de quelque nature que ce soit, il se peut que la limitation ou l’exclusion ci-dessus ne s’appliquera pas à votre égard.
EFFET JURIDIQUE. Le présent contrat décrit certains droits juridiques. Vous pourriez avoir d’autres droits prévus par les lois de votre pays. Le présent contrat ne modifie pas les droits que vous confèrent les lois de votre pays si celles-ci ne le permettent pas.
***************
EULAID:WIN10SDK.RTM.AUG_2018_en-US


*************************************************************************
```

## LLVM 23.1.4 (LLVM-C.dll, libLLVM.dylib, libLLVM.so, lld-link, ld64.lld, ld.lld, llvm-dlltool, llvm-lipo, dsymutil, llvm-objcopy, llvm-dwarfdump, llvm-readobj, llvm-objdump, llvm-symbolizer)

The backend calls LLVM through its C API (`LLVM-C.dll` on Windows, `libLLVM.dylib` on macOS, `libLLVM.so` on Linux), and the link runs `lld-link` and `llvm-dlltool` for Windows PE/COFF outputs, `ld64.lld`, `llvm-lipo`, `dsymutil`, and `llvm-objdump` for macOS Mach-O outputs, and `ld.lld`, `llvm-objcopy`, `llvm-dwarfdump`, `llvm-readobj`, `llvm-objdump`, and `llvm-symbolizer` for Linux ELF executables, `.so` shared objects, and split `.debug` symbols (`src\core\NativeCompiler.LLVM`, `src\core\NativeCompiler.Linker`). On Windows, the redistributed `LLVM-C.dll`, `lld-link.exe`, and `llvm-dlltool.exe` are LLVM's official 23.1.4 releases (`clang+llvm-23.1.4-x86_64-pc-windows-msvc.tar.xz` for Windows x64 and `clang+llvm-23.1.4-aarch64-pc-windows-msvc.tar.xz` for Windows ARM64), unaltered, unpacked at `toolchains\LLVM-23.1.4` (and `toolchains\LLVM-23.1.4-win-arm64` when cross-fetched on Windows x64) (`tools\fetch-toolchains.sh`). On macOS `arm64`, `ld64.lld`, `llvm-lipo`, `dsymutil`, and `llvm-objdump` come unaltered from LLVM's official `LLVM-23.1.4-macOS-ARM64.tar.xz` release, while the project links `libLLVM.dylib` itself in `tools\fetch-toolchains.sh` from that release's static archives (`core`, `bitreader`, `bitwriter`, `irreader`, `linker`, `analysis`, `passes`, `target`, `aarch64`, `x86`) together with a project-written 8-function no-op Zstandard stub (`zstd_stub.c`) and macOS system dynamic libraries (`/usr/lib/libz.1.dylib`, `/usr/lib/libncurses.5.4.dylib`, `/usr/lib/libxml2.2.dylib`, `/usr/lib/libc++.1.dylib`, `/usr/lib/libSystem.B.dylib`), with zero external Homebrew static libraries. On macOS `x64`, because official `llvmorg-23.1.4` publishes no prebuilt macOS X64 binary archive, `libLLVM.dylib`, `ld64.lld`, `llvm-lipo`, `dsymutil`, and `llvm-objdump` are built from LLVM's official source archive `llvm-project-23.1.4.src.tar.xz` (`-DLLVM_BUILD_LLVM_DYLIB=ON -DLLVM_LINK_LLVM_DYLIB=ON -DLLVM_ENABLE_ZSTD=OFF`), linking only macOS system dynamic libraries (`/usr/lib/libz.1.dylib`, `/usr/lib/libedit.3.dylib`, `/usr/lib/libc++.1.dylib`, `/usr/lib/libSystem.B.dylib`). On Linux (`linux-x64` and `linux-arm64`), `ld.lld`, `llvm-objcopy`, `llvm-dwarfdump`, `llvm-readobj`, `llvm-objdump`, and `llvm-symbolizer` come unaltered from LLVM's official `LLVM-23.1.4-Linux-X64.tar.xz` and `LLVM-23.1.4-Linux-ARM64.tar.xz` releases (`tools\fetch-toolchains.sh`), while the project links `libLLVM.so` deterministically from those releases' static archives (`core`, `bitreader`, `bitwriter`, `irreader`, `linker`, `analysis`, `passes`, `target`, `aarch64`, `x86`) together with project-written no-op Zstandard and zlib stubs and dynamic Linux system libraries (`libstdc++.so.6`, `libgcc_s.so.1`, `libm.so.6`, `libc.so.6`), with zero statically bundled third-party libraries. `tests\SelfHost\layout.sh` redistributes `LLVM-C.dll`, `lld-link.exe` and `llvm-dlltool.exe` in the Windows x64 and Windows ARM64 packages, `tests\SelfHost\layout-macos.sh` redistributes `libLLVM.dylib`, `ld64.lld`, `llvm-lipo`, `dsymutil`, and `llvm-objdump` in the macOS packages, and `tests\SelfHost\layout-linux.sh` redistributes `libLLVM.so`, `ld.lld`, `llvm-objcopy`, `llvm-dwarfdump`, `llvm-readobj`, `llvm-objdump`, and `llvm-symbolizer` in the Linux packages. The release archives carry no license file of their own; the license is the LLVM project's, `llvm/LICENSE.TXT` at the tag `llvmorg-23.1.4` (https://github.com/llvm/llvm-project/blob/llvmorg-23.1.4/llvm/LICENSE.TXT). `lld/LICENSE.TXT`, lld's, is the same text but for its legacy license's copyright line, which reads "Copyright (c) 2011-2019 by the contributors listed in CREDITS.TXT".

```text
==============================================================================
The LLVM Project is under the Apache License v2.0 with LLVM Exceptions:
==============================================================================

                                 Apache License
                           Version 2.0, January 2004
                        http://www.apache.org/licenses/

    TERMS AND CONDITIONS FOR USE, REPRODUCTION, AND DISTRIBUTION

    1. Definitions.

      "License" shall mean the terms and conditions for use, reproduction,
      and distribution as defined by Sections 1 through 9 of this document.

      "Licensor" shall mean the copyright owner or entity authorized by
      the copyright owner that is granting the License.

      "Legal Entity" shall mean the union of the acting entity and all
      other entities that control, are controlled by, or are under common
      control with that entity. For the purposes of this definition,
      "control" means (i) the power, direct or indirect, to cause the
      direction or management of such entity, whether by contract or
      otherwise, or (ii) ownership of fifty percent (50%) or more of the
      outstanding shares, or (iii) beneficial ownership of such entity.

      "You" (or "Your") shall mean an individual or Legal Entity
      exercising permissions granted by this License.

      "Source" form shall mean the preferred form for making modifications,
      including but not limited to software source code, documentation
      source, and configuration files.

      "Object" form shall mean any form resulting from mechanical
      transformation or translation of a Source form, including but
      not limited to compiled object code, generated documentation,
      and conversions to other media types.

      "Work" shall mean the work of authorship, whether in Source or
      Object form, made available under the License, as indicated by a
      copyright notice that is included in or attached to the work
      (an example is provided in the Appendix below).

      "Derivative Works" shall mean any work, whether in Source or Object
      form, that is based on (or derived from) the Work and for which the
      editorial revisions, annotations, elaborations, or other modifications
      represent, as a whole, an original work of authorship. For the purposes
      of this License, Derivative Works shall not include works that remain
      separable from, or merely link (or bind by name) to the interfaces of,
      the Work and Derivative Works thereof.

      "Contribution" shall mean any work of authorship, including
      the original version of the Work and any modifications or additions
      to that Work or Derivative Works thereof, that is intentionally
      submitted to Licensor for inclusion in the Work by the copyright owner
      or by an individual or Legal Entity authorized to submit on behalf of
      the copyright owner. For the purposes of this definition, "submitted"
      means any form of electronic, verbal, or written communication sent
      to the Licensor or its representatives, including but not limited to
      communication on electronic mailing lists, source code control systems,
      and issue tracking systems that are managed by, or on behalf of, the
      Licensor for the purpose of discussing and improving the Work, but
      excluding communication that is conspicuously marked or otherwise
      designated in writing by the copyright owner as "Not a Contribution."

      "Contributor" shall mean Licensor and any individual or Legal Entity
      on behalf of whom a Contribution has been received by Licensor and
      subsequently incorporated within the Work.

    2. Grant of Copyright License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      copyright license to reproduce, prepare Derivative Works of,
      publicly display, publicly perform, sublicense, and distribute the
      Work and such Derivative Works in Source or Object form.

    3. Grant of Patent License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      (except as stated in this section) patent license to make, have made,
      use, offer to sell, sell, import, and otherwise transfer the Work,
      where such license applies only to those patent claims licensable
      by such Contributor that are necessarily infringed by their
      Contribution(s) alone or by combination of their Contribution(s)
      with the Work to which such Contribution(s) was submitted. If You
      institute patent litigation against any entity (including a
      cross-claim or counterclaim in a lawsuit) alleging that the Work
      or a Contribution incorporated within the Work constitutes direct
      or contributory patent infringement, then any patent licenses
      granted to You under this License for that Work shall terminate
      as of the date such litigation is filed.

    4. Redistribution. You may reproduce and distribute copies of the
      Work or Derivative Works thereof in any medium, with or without
      modifications, and in Source or Object form, provided that You
      meet the following conditions:

      (a) You must give any other recipients of the Work or
          Derivative Works a copy of this License; and

      (b) You must cause any modified files to carry prominent notices
          stating that You changed the files; and

      (c) You must retain, in the Source form of any Derivative Works
          that You distribute, all copyright, patent, trademark, and
          attribution notices from the Source form of the Work,
          excluding those notices that do not pertain to any part of
          the Derivative Works; and

      (d) If the Work includes a "NOTICE" text file as part of its
          distribution, then any Derivative Works that You distribute must
          include a readable copy of the attribution notices contained
          within such NOTICE file, excluding those notices that do not
          pertain to any part of the Derivative Works, in at least one
          of the following places: within a NOTICE text file distributed
          as part of the Derivative Works; within the Source form or
          documentation, if provided along with the Derivative Works; or,
          within a display generated by the Derivative Works, if and
          wherever such third-party notices normally appear. The contents
          of the NOTICE file are for informational purposes only and
          do not modify the License. You may add Your own attribution
          notices within Derivative Works that You distribute, alongside
          or as an addendum to the NOTICE text from the Work, provided
          that such additional attribution notices cannot be construed
          as modifying the License.

      You may add Your own copyright statement to Your modifications and
      may provide additional or different license terms and conditions
      for use, reproduction, or distribution of Your modifications, or
      for any such Derivative Works as a whole, provided Your use,
      reproduction, and distribution of the Work otherwise complies with
      the conditions stated in this License.

    5. Submission of Contributions. Unless You explicitly state otherwise,
      any Contribution intentionally submitted for inclusion in the Work
      by You to the Licensor shall be under the terms and conditions of
      this License, without any additional terms or conditions.
      Notwithstanding the above, nothing herein shall supersede or modify
      the terms of any separate license agreement you may have executed
      with Licensor regarding such Contributions.

    6. Trademarks. This License does not grant permission to use the trade
      names, trademarks, service marks, or product names of the Licensor,
      except as required for reasonable and customary use in describing the
      origin of the Work and reproducing the content of the NOTICE file.

    7. Disclaimer of Warranty. Unless required by applicable law or
      agreed to in writing, Licensor provides the Work (and each
      Contributor provides its Contributions) on an "AS IS" BASIS,
      WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or
      implied, including, without limitation, any warranties or conditions
      of TITLE, NON-INFRINGEMENT, MERCHANTABILITY, or FITNESS FOR A
      PARTICULAR PURPOSE. You are solely responsible for determining the
      appropriateness of using or redistributing the Work and assume any
      risks associated with Your exercise of permissions under this License.

    8. Limitation of Liability. In no event and under no legal theory,
      whether in tort (including negligence), contract, or otherwise,
      unless required by applicable law (such as deliberate and grossly
      negligent acts) or agreed to in writing, shall any Contributor be
      liable to You for damages, including any direct, indirect, special,
      incidental, or consequential damages of any character arising as a
      result of this License or out of the use or inability to use the
      Work (including but not limited to damages for loss of goodwill,
      work stoppage, computer failure or malfunction, or any and all
      other commercial damages or losses), even if such Contributor
      has been advised of the possibility of such damages.

    9. Accepting Warranty or Additional Liability. While redistributing
      the Work or Derivative Works thereof, You may choose to offer,
      and charge a fee for, acceptance of support, warranty, indemnity,
      or other liability obligations and/or rights consistent with this
      License. However, in accepting such obligations, You may act only
      on Your own behalf and on Your sole responsibility, not on behalf
      of any other Contributor, and only if You agree to indemnify,
      defend, and hold each Contributor harmless for any liability
      incurred by, or claims asserted against, such Contributor by reason
      of your accepting any such warranty or additional liability.

    END OF TERMS AND CONDITIONS

    APPENDIX: How to apply the Apache License to your work.

      To apply the Apache License to your work, attach the following
      boilerplate notice, with the fields enclosed by brackets "[]"
      replaced with your own identifying information. (Don't include
      the brackets!)  The text should be enclosed in the appropriate
      comment syntax for the file format. We also recommend that a
      file or class name and description of purpose be included on the
      same "printed page" as the copyright notice for easier
      identification within third-party archives.

    Copyright [yyyy] [name of copyright owner]

    Licensed under the Apache License, Version 2.0 (the "License");
    you may not use this file except in compliance with the License.
    You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

    Unless required by applicable law or agreed to in writing, software
    distributed under the License is distributed on an "AS IS" BASIS,
    WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
    See the License for the specific language governing permissions and
    limitations under the License.


---- LLVM Exceptions to the Apache 2.0 License ----

As an exception, if, as a result of your compiling your source code, portions
of this Software are embedded into an Object form of such source code, you
may redistribute such embedded portions in such Object form without complying
with the conditions of Sections 4(a), 4(b) and 4(d) of the License.

In addition, if you combine or link compiled forms of this Software with
software that is licensed under the GPLv2 ("Combined Software") and if a
court of competent jurisdiction determines that the patent provision (Section
3), the indemnity provision (Section 9) or other Section of the License
conflicts with the conditions of the GPLv2, you may retroactively and
prospectively choose to deem waived or otherwise exclude such Section(s) of
the License, but only in their entirety and only with respect to the Combined
Software.

==============================================================================
Software from third parties included in the LLVM Project:
==============================================================================
The LLVM Project contains third party software which is under different license
terms. All such code will be identified clearly using at least one of two
mechanisms:
1) It will be in a separate directory tree with its own `LICENSE.txt` or
   `LICENSE` file at the top containing the specific license and restrictions
   which apply to that software, or
2) It will contain specific license and restriction terms at the top of every
   file.

==============================================================================
Legacy LLVM License (https://llvm.org/docs/DeveloperPolicy.html#legacy):
==============================================================================
University of Illinois/NCSA
Open Source License

Copyright (c) 2003-2019 University of Illinois at Urbana-Champaign.
All rights reserved.

Developed by:

    LLVM Team

    University of Illinois at Urbana-Champaign

    http://llvm.org

Permission is hereby granted, free of charge, to any person obtaining a copy of
this software and associated documentation files (the "Software"), to deal with
the Software without restriction, including without limitation the rights to
use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies
of the Software, and to permit persons to whom the Software is furnished to do
so, subject to the following conditions:

    * Redistributions of source code must retain the above copyright notice,
      this list of conditions and the following disclaimers.

    * Redistributions in binary form must reproduce the above copyright notice,
      this list of conditions and the following disclaimers in the
      documentation and/or other materials provided with the distribution.

    * Neither the names of the LLVM Team, University of Illinois at
      Urbana-Champaign, nor the names of its contributors may be used to
      endorse or promote products derived from this Software without specific
      prior written permission.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS
FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.  IN NO EVENT SHALL THE
CONTRIBUTORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS WITH THE
SOFTWARE.
```

LLVM's Windows x64 and Windows ARM64 official releases both link the same three libraries into these binaries statically, at the versions `llvm/utils/release/build_llvm_release.bat` at `llvmorg-23.1.4` pins (confirmed by binary inspection of both `win-x64` and `win-arm64` `LLVM-C.dll`, `lld-link.exe`, and `llvm-dlltool.exe`): zlib 1.3.2 (all three), Zstandard 1.5.7 (`LLVM-C.dll` and `lld-link.exe`), and libxml2 2.9.12 (`lld-link.exe`). On macOS `arm64`, the official `LLVM-23.1.4-macOS-ARM64.tar.xz` tools (`ld64.lld`, `llvm-lipo`, `dsymutil`, `llvm-objdump`) link zlib (`/usr/lib/libz.1.dylib`) and libxml2 (`/usr/lib/libxml2.2.dylib`, in `ld64.lld`) dynamically from macOS rather than statically, while linking Zstandard statically (exact Zstandard patch version built by upstream LLVM's macOS release pipeline is not embedded in the binaries; covered by the BSD license below), and the project-linked `libLLVM.dylib` uses the 8-function no-op stub with no static third-party libraries. On macOS `x64`, the tools and `libLLVM.dylib` built from `llvm-project-23.1.4.src.tar.xz` with `-DLLVM_ENABLE_ZSTD=OFF` link only macOS system dynamic libraries and no static third-party libraries. The licenses of the three statically linked libraries follow.

### zlib 1.3.2

Source: https://github.com/madler/zlib, tag `v1.3.2`, `LICENSE`.

```text
Copyright notice:

 (C) 1995-2026 Jean-loup Gailly and Mark Adler

  This software is provided 'as-is', without any express or implied
  warranty.  In no event will the authors be held liable for any damages
  arising from the use of this software.

  Permission is granted to anyone to use this software for any purpose,
  including commercial applications, and to alter it and redistribute it
  freely, subject to the following restrictions:

  1. The origin of this software must not be misrepresented; you must not
     claim that you wrote the original software. If you use this software
     in a product, an acknowledgment in the product documentation would be
     appreciated but is not required.
  2. Altered source versions must be plainly marked as such, and must not be
     misrepresented as being the original software.
  3. This notice may not be removed or altered from any source distribution.

  Jean-loup Gailly        Mark Adler
  jloup@gzip.org          madler@alumni.caltech.edu
```

### Zstandard 1.5.7

Source: https://github.com/facebook/zstd, tag `v1.5.7`, `LICENSE` (Zstandard is dual-licensed under this BSD license and the GPLv2; it is used here under the BSD license).

```text
BSD License

For Zstandard software

Copyright (c) Meta Platforms, Inc. and affiliates. All rights reserved.

Redistribution and use in source and binary forms, with or without modification,
are permitted provided that the following conditions are met:

 * Redistributions of source code must retain the above copyright notice, this
   list of conditions and the following disclaimer.

 * Redistributions in binary form must reproduce the above copyright notice,
   this list of conditions and the following disclaimer in the documentation
   and/or other materials provided with the distribution.

 * Neither the name Facebook, nor Meta, nor the names of its contributors may
   be used to endorse or promote products derived from this software without
   specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND
ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED
WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR
ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES
(INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES;
LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON
ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS
SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

### libxml2 2.9.12

Source: https://gitlab.gnome.org/GNOME/libxml2, tag `v2.9.12`, `Copyright`.

```text
Except where otherwise noted in the source code (e.g. the files hash.c,
list.c and the trio files, which are covered by a similar licence but
with different Copyright notices) all the files are:

 Copyright (C) 1998-2012 Daniel Veillard.  All Rights Reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is fur-
nished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FIT-
NESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.  IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.
```

## .NET's Run-Time Assemblies (Microsoft.NETCore.App.Runtime.win-x64 10.0.12)

`ncs` binds programs against four assemblies of Microsoft's runtime pack, the NuGet package `Microsoft.NETCore.App.Runtime.win-x64` 10.0.12 (its `runtimes\win-x64\lib\net10.0`), read as metadata, never run: `System.Private.CoreLib.dll`, `System.Runtime.dll`, `System.Linq.dll` and `System.Security.Cryptography.dll` (© Microsoft Corporation). The C# frontend's build copies them, unaltered, into `runtime-pack` beside the compiler, `tests\SelfHost` beside the native `ncs`, and `tests\SelfHost\layout.sh` into the layout's `bin\runtime-pack`, so the layout and its zip redistribute them in that binary form. The package's license is the MIT license: the license expression its `.nuspec` gives, and its `LICENSE.TXT`, below; their third-party notices are the package's `THIRD-PARTY-NOTICES.TXT`. Both go into `runtime-pack` with the assemblies, under their own names; they are byte for byte dotnet/runtime's `LICENSE.TXT` and `THIRD-PARTY-NOTICES.TXT` at the tag `v10.0.9` (`upstream\runtime`). The installed runtime's own copies, under that installation's Microsoft .NET Library terms, are not laid out. The pinned reference pack (`Microsoft.NETCore.App.Ref` 10.0.9), which TO-DO "Distribution: One Package of ncs and npas" names, is not laid out: `tests\SelfHost\implementation.md`, "The clean-machine layout", says why.

```text
The MIT License (MIT)

Copyright (c) .NET Foundation and Contributors

All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## WiX Toolset 5.0.2 (WixToolset.Sdk, WixToolset.UI.wixext)

The installer, the MSI that `tests\SelfHost\layout.sh` builds of the layout (`tests\SelfHost\installer`), is built with the WiX Toolset 5.0.2: the NuGet packages `WixToolset.Sdk` 5.0.2 and `WixToolset.UI.wixext` 5.0.2, which the build restores; neither is in the repository or the layout. Their `.nuspec` files give the license expression `MS-RL`, the Microsoft Reciprocal License, and "Copyright (c) .NET Foundation and contributors. All rights reserved."; no maintenance-fee agreement comes with them (WiX 6 and later, which have one, are not used). The MSI carries some of WiX's own, in its tables: the UI extension's installation pages (`WixUI_InstallDir`), with their texts and bitmaps, and its custom action DLL (`WixUiCa`), with which the pages check the folder chosen and print the license; nothing of WiX is installed on disk or is in the zip. Their source, which section 3(A) of the license asks to provide with them, is WiX's at the tag `v5.0.2`: https://github.com/wixtoolset/wix/tree/v5.0.2 (the UI extension in `src\ext\UI`). The license text, as WiX's `LICENSE.TXT` at that tag gives it:

```text
Copyright (c) .NET Foundation and contributors.
This software is released under the Microsoft Reciprocal License (MS-RL) (the "License"); you may not use the software except in compliance with the License.

The text of the Microsoft Reciprocal License (MS-RL) can be found online at:
 http://opensource.org/licenses/ms-rl


Microsoft Reciprocal License (MS-RL)

This license governs use of the accompanying software. If you use the software, you accept this license. If you do not accept the license, do not use the software.

1. Definitions
 The terms "reproduce," "reproduction," "derivative works," and "distribution" have the same meaning here as under U.S. copyright law.
 A "contribution" is the original software, or any additions or changes to the software.
 A "contributor" is any person that distributes its contribution under this license.
 "Licensed patents" are a contributor's patent claims that read directly on its contribution.

2. Grant of Rights
 (A) Copyright Grant- Subject to the terms of this license, including the license conditions and limitations in section 3, each contributor grants you a non-exclusive, worldwide, royalty-free copyright license to reproduce its contribution, prepare derivative works of its contribution, and distribute its contribution or any derivative works that you create.
 (B) Patent Grant- Subject to the terms of this license, including the license conditions and limitations in section 3, each contributor grants you a non-exclusive, worldwide, royalty-free license under its licensed patents to make, have made, use, sell, offer for sale, import, and/or otherwise dispose of its contribution in the software or derivative works of the contribution in the software.

3. Conditions and Limitations
 (A) Reciprocal Grants- For any file you distribute that contains code from the software (in source code or binary format), you must provide recipients the source code to that file along with a copy of this license, which license will govern that file. You may license other files that are entirely your own work and do not contain code from the software under any terms you choose.
 (B) No Trademark License- This license does not grant you rights to use any contributors' name, logo, or trademarks.
 (C) If you bring a patent claim against any contributor over patents that you claim are infringed by the software, your patent license from such contributor to the software ends automatically.
 (D) If you distribute any portion of the software, you must retain all copyright, patent, trademark, and attribution notices that are present in the software.
 (E) If you distribute any portion of the software in source code form, you may do so only under this license by including a complete copy of this license with your distribution. If you distribute any portion of the software in compiled or object code form, you may only do so under a license that complies with this license.
 (F) The software is licensed "as-is." You bear the risk of using it. The contributors give no express warranties, guarantees or conditions. You may have additional consumer rights under your local laws which this license cannot change. To the extent permitted under your local laws, the contributors exclude the implied warranties of merchantability, fitness for a particular purpose and non-infringement.
```

## OpenSSL 3 (libssl.3.dylib / libssl.so.3, libcrypto.3.dylib / libcrypto.so.3 — macOS and Linux TLS, Informational Only — Not Shipped)

**Informational notice for a library not shipped by this repository or its packages:** on macOS and Linux, `System.Net.Security.SslStream` (`runtime\NativeCore\System\Net\Security\SslStream.cs`) dynamically loads a system- or user-installed copy of OpenSSL 3 (`libssl.3.dylib` and `libcrypto.3.dylib` on macOS; `libssl.so.3` and `libcrypto.so.3` on Linux) at run time for TLS 1.2 and TLS 1.3 protocol framing via memory BIOs. X.509 certificate trust evaluation uses Apple's `Security.framework` Keychain APIs on macOS and OpenSSL 3's default system CA store (`SSL_CTX_set_default_verify_paths`) on Linux. On Linux, compiled programs also dynamically link the target machine's system `glibc` (`libc.so.6`, `libm.so.6`, `libpthread.so.0`, `libdl.so.2`), `libgcc_s.so.1`, and (when culture APIs are used) system ICU (`libicuuc.so` / `libicui18n.so`); none of these system libraries are statically bundled or redistributed by this repository or its packages. Neither this repository nor any DevTools installer or archive bundles OpenSSL 3; users who install or redistribute OpenSSL 3 alongside their compiled programs do so under OpenSSL 3's Apache License, Version 2.0 (https://www.openssl.org/source/apache-license-2.0.txt; Copyright (c) 1998-2025 The OpenSSL Project Authors. All rights reserved.).

```text
Copyright 1998-2025 The OpenSSL Project Authors. All Rights Reserved.

Licensed under the Apache License 2.0 (the "License").  You may not use
this file except in compliance with the License.  You can obtain a copy
in the file LICENSE in the source distribution or at
https://www.openssl.org/source/license.html
```

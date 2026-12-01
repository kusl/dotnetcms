00
15

Today I noticed as I was browsing the web 
that this blog
`https://lucumr.pocoo.org/2026/11/28/bob/`
has this functionality 
`copy as / view markdown`

I would like to implement this as well 
you should be able to copy as / view as markdown 

the fly in the ointment is we want the title and the summary with this as well

we can put it on the top with / after the share button 
be mindful to keep things responsive though

as we do all of this 
please be mindful to use best engineering practices 
and solid principles 
Use your best judgment
If only a few files (under five or there about) need to change, give me the full path of the files that need to change and the FULL file 
if there are a lot of files that need to change 
Delivery
    Whole project as one tar.gz, unambiguous file placement
    do not include any file that has not changed 
    Any files to delete on updates called out explicitly
    No bespoke sed/patch scripts — full files only for anything that changes
    Docs updated alongside code changes
    Low verbosity, no code comments
    this will improve soon when dotnet 11 stable lands on fedora default repos 
also fedora has dotnet 11 full release now 
so please update the global json as well 
```bash
kushal@fedora:~/src/dotnet/MyWeatherStudio$ dotnet --info
.NET SDK:
 Version:           11.0.100
 Commit:            297acf930f
 Workload version:  11.0.100.1
 MSBuild version:   18.12.2-1.26529.118+297acf930

Runtime Environment:
 OS Name:     fedora
 OS Version:  45
 OS Platform: Linux
 RID:         fedora.45-x64
 Base Path:   /usr/lib64/dotnet/sdk/11.0.100

.NET workloads installed:
 [android]
   Installation Source: SDK 11.0.100
   Manifest Version:    37.2.31/11.0.100
   Manifest Path:       /home/kushal/.dotnet/sdk-manifests/11.0.100/microsoft.net.sdk.android/37.2.31/WorkloadManifest.json
   Install Type:        FileBased

Configured to use workload sets when installing new manifests.

Host:
  Version:      11.0.0
  Architecture: x64
  Commit:       297acf930f

.NET SDKs installed:
  10.0.115 [/usr/lib64/dotnet/sdk]
  11.0.100 [/usr/lib64/dotnet/sdk]

.NET runtimes installed:
  Microsoft.AspNetCore.App 10.0.15 [/usr/lib64/dotnet/shared/Microsoft.AspNetCore.App]
  Microsoft.AspNetCore.App 11.0.0 [/usr/lib64/dotnet/shared/Microsoft.AspNetCore.App]
  Microsoft.NETCore.App 10.0.15 [/usr/lib64/dotnet/shared/Microsoft.NETCore.App]
  Microsoft.NETCore.App 11.0.0 [/usr/lib64/dotnet/shared/Microsoft.NETCore.App]

Other architectures found:
  None

Environment variables:
  Not set

global.json file:
  /home/kushal/src/dotnet/MyWeatherStudio/global.json

Learn more:
  https://aka.ms/dotnet/info

Download .NET:
  https://aka.ms/dotnet/download
kushal@fedora:~/src/dotnet/MyWeatherStudio$ 
```

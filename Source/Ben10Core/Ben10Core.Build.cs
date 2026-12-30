using UnrealBuildTool;

public class Ben10Core : ModuleRules
{
	public Ben10Core(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;

		PublicDependencyModuleNames.AddRange(new string[]
		{
			"Core",
			"CoreUObject",
			"Engine",
			"InputCore",
			"EnhancedInput",
			"MotionWarping",
			"Niagara",
			"UMG",
			"Slate",
			"SlateCore",
			"GameplayTags",
			"GameplayTasks",
			"AIModule",
			"NavigationSystem",
			"PhysicsCore"
		});

		PrivateDependencyModuleNames.AddRange(new string[]
		{
			"RenderCore",
			"RHI",
			"ApplicationCore"
		});

		if (Target.Platform == UnrealTargetPlatform.Android)
		{
			// Android needs an explicit manifest/feature descriptor.
			AdditionalPropertiesForReceipt.Add("AndroidPlugin",
				System.IO.Path.Combine(ModuleDirectory, "Ben10Core_APL.xml"));
		}
	}
}

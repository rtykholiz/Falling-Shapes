using UnityEngine;

// Фізичні матеріали з налаштувань GameConfig, а не з окремих асетів
public static class PhysicsMaterialFactory
{
    // Без тертя, як у прототипі (там фігури — гладкі кола); пружність береться більша з двох
    public static PhysicsMaterial CreateBouncy(string materialName, float bounciness)
    {
        return new PhysicsMaterial(materialName)
        {
            bounciness = bounciness,
            dynamicFriction = 0f,
            staticFriction = 0f,
            bounceCombine = PhysicsMaterialCombine.Maximum,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };
    }
}

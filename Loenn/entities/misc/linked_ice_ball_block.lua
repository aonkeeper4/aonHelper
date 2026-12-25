local utils = require("utils")
local drawableSprite = require("structs.drawable_sprite")
local drawableLine = require("structs.drawable_line")
local objectDepths = require("consts.object_depths")
local fakeTilesHelper = require("helpers.fake_tiles")

local linkedIceBallBlock = {}

linkedIceBallBlock.name = "aonHelper/LinkedIceBallBlock"
linkedIceBallBlock.depth = -9000
linkedIceBallBlock.nodeLimits = { 1, -1 }
linkedIceBallBlock.nodeVisibility = "never"
linkedIceBallBlock.warnBelowSize = { 16, 16 }

linkedIceBallBlock.placements = {
    name = "linked_ice_ball_block",
    data = {
        width = 16,
        height = 16,
        depth = -9000,
        tileType = fakeTilesHelper.getPlacementMaterial("tilesFg"),
        spriteDir = "",
        sfxPath = "event:/aonHelper/misc/linkediceballblock",
        crackParticleColor = "629bf8",
        breakParticleColor = "a3ecff",
        flagOnBreak = ""
    }
}

linkedIceBallBlock.fieldOrder = {
    "x", "y", "width", "height",
    "depth",
    "tileType", "spriteDir", "sfxPath",
    "crackParticleColor", "breakParticleColor",
    "flagOnBreak"
}
linkedIceBallBlock.fieldInformation = {
    depth = {
        fieldType = "integer",
        options = objectDepths,
        editable = true
    },
    tileType = {
        options = function() return fakeTilesHelper.getTilesOptions("tilesFg") end,
        editable = false
    },
    crackParticleColor = {
        fieldType = "color"
    },
    breakParticleColor = {
        fieldType = "color"
    }
}

local function getTheme(entity)
    local spriteDir = (entity.spriteDir or "") ~= ""
        and entity.spriteDir
        or "objects/aonHelper/linkedIceBallBlock"
    return {
        blockTileType = entity.tileType or "3",
        iceBallTexture = spriteDir .. "/iceBall00",
        centerTexture = spriteDir .. "/center00"
    }
end

function linkedIceBallBlock.sprite(room, entity)
    local x, y = entity.x or 0, entity.y or 0
    local width, height = entity.width or 16, entity.height or 16
    local halfWidth, halfHeight = math.floor(width / 2), math.floor(height / 2)
    local centerX, centerY = x + halfWidth, y + halfHeight

    local nodes = entity.nodes or { { x = 0, y = 0 } }

    local theme = getTheme(entity)

    local sprites = {}

    local tileX, tileY = math.floor(x / 8), math.floor(y / 8)
    local blockMaterial = fakeTilesHelper.getMaterialMatrix(entity, theme.blockTileType)
    local blockFakeTiles = fakeTilesHelper.generateFakeTiles(room, tileX, tileY, blockMaterial, "tilesFg", false)
    local blockSprites = fakeTilesHelper.generateFakeTilesSprites(room, tileX, tileY, blockFakeTiles, "tilesFg", x, y, { 1.0, 1.0, 1.0, 1.0 })
    for _, sprite in ipairs(blockSprites) do
        table.insert(sprites, sprite)
    end

    local centerSprite = drawableSprite.fromTexture(theme.centerTexture, entity)
    centerSprite:setPosition(centerX, centerY)
    table.insert(sprites, centerSprite)

    for _, node in ipairs(nodes) do
        local nodeX, nodeY = node.x or 0, node.y or 0

        local nodeLine = drawableLine.fromPoints({ centerX, centerY, nodeX, nodeY }, { 1.0, 1.0, 1.0, 0.2 }, 1)
        nodeLine.depth = -1
        for _, nodeLineSprite in ipairs(nodeLine:getDrawableSprite()) do
            table.insert(sprites, nodeLineSprite)
        end

        local iceBallSprite = drawableSprite.fromTexture(theme.iceBallTexture, entity)
        iceBallSprite:setPosition(nodeX, nodeY)
        iceBallSprite.depth = -1
        table.insert(sprites, iceBallSprite)
    end

    return sprites
end

function linkedIceBallBlock.selection(room, entity)
    local x, y = entity.x or 0, entity.y or 0
    local width, height = entity.width or 16, entity.height or 16

    local nodes = entity.nodes or { { x = 0, y = 0 } }

    local theme = getTheme(entity)

    local mainRectangle = utils.rectangle(x, y, width, height)

    local nodeRectangles = {}
    for _, node in ipairs(nodes) do
        local nodeX, nodeY = node.x or 0, node.y or 0
        local nodeRectangle = utils.rectangle(nodeX - 10, nodeY - 6, 20, 16)
        table.insert(nodeRectangles, nodeRectangle)
    end

    return mainRectangle, nodeRectangles
end

return linkedIceBallBlock
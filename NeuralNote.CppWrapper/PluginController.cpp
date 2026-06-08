/*
VST3 Plugin Controller - Parameter Management and UI
Handles plugin parameters and communication with editor
*/

#include "VST3/public.sdk/source/vst/vsteditcontroller.h"
#include "VST3/pluginterfaces/base/ibstream.h"

using namespace Steinberg;
using namespace Steinberg::Vst;

// Parameter IDs
enum ParameterIds
{
    kNoteSensitivityId = 0,
    kSplitSensitivityId = 1,
    kMinNoteDurationId = 2,
    kRecordingId = 3
};

class NeuralNoteController : public EditControllerEx1
{
public:
    NeuralNoteController();

    tresult PLUGIN_API initialize(FUnknown* context) SMTG_OVERRIDE;
    tresult PLUGIN_API terminate() SMTG_OVERRIDE;

    tresult PLUGIN_API setComponentState(IBStream* state) SMTG_OVERRIDE;

    tresult PLUGIN_API notify(IMessage* message) SMTG_OVERRIDE;

protected:
    OwnPtr<Parameter> parameters[4];
};

NeuralNoteController::NeuralNoteController()
{
}

tresult NeuralNoteController::initialize(FUnknown* context)
{
    if (EditControllerEx1::initialize(context) != kResultOk)
        return kResultFailed;

    // Note Sensitivity (0.05 - 0.95)
    parameters[kNoteSensitivityId] = new RangeParameter(
        USTRING("Note Sensitivity"),
        kNoteSensitivityId,
        USTRING(""),
        0.3,  // default
        1.0,  // max
        0.0   // min
    );
    addParameter(parameters[kNoteSensitivityId]);

    // Split Sensitivity (0.05 - 0.95)
    parameters[kSplitSensitivityId] = new RangeParameter(
        USTRING("Split Sensitivity"),
        kSplitSensitivityId,
        USTRING(""),
        0.5,  // default
        1.0,  // max
        0.0   // min
    );
    addParameter(parameters[kSplitSensitivityId]);

    // Min Note Duration (50 - 500 ms)
    parameters[kMinNoteDurationId] = new RangeParameter(
        USTRING("Min Note Duration"),
        kMinNoteDurationId,
        USTRING("ms"),
        100,  // default
        500,  // max
        50    // min
    );
    addParameter(parameters[kMinNoteDurationId]);

    // Recording state (bypass)
    parameters[kRecordingId] = new RangeParameter(
        USTRING("Recording"),
        kRecordingId,
        USTRING(""),
        0.0,  // default
        1.0,  // max
        0.0   // min
    );
    addParameter(parameters[kRecordingId]);

    return kResultOk;
}

tresult NeuralNoteController::terminate()
{
    return EditControllerEx1::terminate();
}

tresult NeuralNoteController::setComponentState(IBStream* state)
{
    if (!state)
        return kResultFailed;

    // Deserialize component state
    IBStreamer streamer(state, kLittleEndian);
    float noteSensitivity, splitSensitivity, minDuration;
    int recording;

    if (!streamer.readFloat(noteSensitivity))
        return kResultFailed;
    if (!streamer.readFloat(splitSensitivity))
        return kResultFailed;
    if (!streamer.readFloat(minDuration))
        return kResultFailed;
    if (!streamer.readInt32(recording))
        return kResultFailed;

    // Update parameter values
    setParamNormalized(kNoteSensitivityId, noteSensitivity);
    setParamNormalized(kSplitSensitivityId, splitSensitivity);
    setParamNormalized(kMinNoteDurationId, minDuration / 500.0f);
    setParamNormalized(kRecordingId, recording ? 1.0f : 0.0f);

    return kResultOk;
}

tresult NeuralNoteController::notify(IMessage* message)
{
    if (!message)
        return kResultFalse;

    const char* msgId = message->getMessageID();

    // Handle parameter change notifications from processor
    if (strcmp(msgId, "ParameterChanged") == 0)
    {
        int paramId = 0;
        double value = 0.0;
        if (message->getAttributes()->getInt("id", paramId) == kResultOk &&
            message->getAttributes()->getDouble("value", value) == kResultOk)
        {
            setParamNormalized(paramId, value);
        }
    }

    return EditControllerEx1::notify(message);
}

// Factory
FUnknown* createNeuralNoteController(void*)
{
    return (IEditController*)new NeuralNoteController();
}

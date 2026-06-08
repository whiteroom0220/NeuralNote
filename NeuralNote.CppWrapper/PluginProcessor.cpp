/*
VST3 Plugin Processor - Main Audio Processing
Handles audio buffer management and real-time processing
*/

#include "VST3/base/source/fobject.h"
#include "VST3/public.sdk/source/vst/vsteditcontroller.h"
#include "VST3/public.sdk/source/vst/vstcomponent.h"
#include "VST3/pluginterfaces/vst/ivstaudioprocessor.h"
#include "VST3/pluginterfaces/base/ibstream.h"
#include "../RTNeuralBridge.h"

using namespace Steinberg;
using namespace Steinberg::Vst;

class NeuralNoteProcessor : public AudioEffect
{
public:
    NeuralNoteProcessor();
    ~NeuralNoteProcessor();

    tresult PLUGIN_API initialize(FUnknown* context) SMTG_OVERRIDE;
    tresult PLUGIN_API terminate() SMTG_OVERRIDE;

    tresult PLUGIN_API setActive(TBool state) SMTG_OVERRIDE;

    tresult PLUGIN_API process(ProcessData& data) SMTG_OVERRIDE;

    tresult PLUGIN_API setState(IBStream* state) SMTG_OVERRIDE;
    tresult PLUGIN_API getState(IBStream* state) SMTG_OVERRIDE;

private:
    // P/Invoke delegates from C#
    typedef void (*ProcessAudioDelegate)(float* data, int count, int sampleRate);
    typedef void (*SendMidiNoteDelegate)(int note, int velocity, double timestamp);
    typedef void (*StartRecordingDelegate)();
    typedef void (*StopRecordingDelegate)();

    ProcessAudioDelegate m_processAudio = nullptr;
    SendMidiNoteDelegate m_sendMidiNote = nullptr;
    StartRecordingDelegate m_startRecording = nullptr;
    StopRecordingDelegate m_stopRecording = nullptr;

    bool m_isRecording = false;
    int m_sampleRate = 44100;
};

NeuralNoteProcessor::NeuralNoteProcessor()
{
    setControllerClass(NeuralNoteControllerUID);
}

NeuralNoteProcessor::~NeuralNoteProcessor()
{
}

tresult NeuralNoteProcessor::initialize(FUnknown* context)
{
    if (AudioEffect::initialize(context) != kResultOk)
        return kResultFailed;

    addAudioInput(STR16("Mono Input"), SpeakerArr::kMono);
    addAudioOutput(STR16("Mono Output"), SpeakerArr::kMono);
    addEventInput(STR16("Event Input"), 16);
    addEventOutput(STR16("Event Output"), 16);

    // Initialize C# audio processor via P/Invoke
    // TODO: Call C# InitializeProcessor(sampleRate)

    return kResultOk;
}

tresult NeuralNoteProcessor::terminate()
{
    // Cleanup C# processor
    // TODO: Call C# CleanupProcessor()
    return AudioEffect::terminate();
}

tresult NeuralNoteProcessor::setActive(TBool state)
{
    if (state)
    {
        // Start recording
        m_isRecording = true;
        if (m_startRecording)
            m_startRecording();
    }
    else
    {
        // Stop recording
        m_isRecording = false;
        if (m_stopRecording)
            m_stopRecording();
    }
    return kResultOk;
}

tresult NeuralNoteProcessor::process(ProcessData& data)
{
    if (!m_isRecording || !data.inputs || !data.outputs)
        return kResultOk;

    // Get input/output pointers
    float** inputs = data.inputs[0].channelBuffers32;
    float** outputs = data.outputs[0].channelBuffers32;
    int sampleCount = data.numSamples;

    if (inputs && outputs)
    {
        // Process audio through C#
        if (m_processAudio)
            m_processAudio(inputs[0], sampleCount, m_sampleRate);

        // Copy input to output (pass-through)
        if (inputs[0] != outputs[0])
            std::copy(inputs[0], inputs[0] + sampleCount, outputs[0]);
    }

    return kResultOk;
}

tresult NeuralNoteProcessor::setState(IBStream* state)
{
    if (!state)
        return kResultFailed;
    // TODO: Deserialize plugin state
    return kResultOk;
}

tresult NeuralNoteProcessor::getState(IBStream* state)
{
    if (!state)
        return kResultFailed;
    // TODO: Serialize plugin state
    return kResultOk;
}

// Factory
FUnknown* createNeuralNoteProcessor(void*)
{
    return (IEditController*)new NeuralNoteProcessor();
}
